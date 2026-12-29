using System.Buffers;
using System.Net;
using YandexMusic.Http;
using YandexMusic.Models.Tracks;

namespace YandexMusic.Endpoints;

/// <summary>Streaming and ranged download support for <see cref="TracksClient"/>.</summary>
internal sealed partial class TracksClient
{
    private const int StreamBlockSize = 64 * 1024;
    private const int MaxTotalStreamFailures = 100;
    private static readonly TimeSpan[] RetryDelays = [TimeSpan.Zero, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(3)];

    /// <inheritdoc />
    public async Task StreamAsync(
        TrackFileDownloadInfo file,
        Stream destination,
        long startByte = 0,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(destination);
        if (startByte < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(startByte), "The start byte must not be negative.");
        }

        using var state = StreamingState.Create(file, startByte, withDecryptor: true);
        var buffer = ArrayPool<byte>.Shared.Rent(StreamBlockSize);
        try
        {
            while (!state.IsFinished)
            {
                await DelayRetryAsync(state, cancellationToken).ConfigureAwait(false);
                try
                {
                    await StreamAttemptAsync(state, destination, buffer, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (YandexMusicApiException ex) when (IsRejectionStatus(ex.StatusCode))
                {
                    if (!HandleRejection(state))
                    {
                        throw;
                    }
                }
                catch (Exception ex) when (ex is IOException or HttpRequestException)
                {
                    if (!ScheduleRetry(state))
                    {
                        throw;
                    }
                }
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    /// <inheritdoc />
    public async Task<long> GetSizeAsync(TrackFileDownloadInfo file, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(file);

        using var state = StreamingState.Create(file, 0, withDecryptor: false);
        while (state.Size is null)
        {
            await DelayRetryAsync(state, cancellationToken).ConfigureAwait(false);
            try
            {
                if (state.LinkExpired)
                {
                    await RenewLinkAsync(state, cancellationToken).ConfigureAwait(false);
                }

                using var request = CreateRangeRequest(state.CurrentUrl, state.Position);
                using var response = await _connection
                    .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
                    .ConfigureAwait(false);

                var status = (int)response.StatusCode;
                if (status == (int)HttpStatusCode.RequestedRangeNotSatisfiable)
                {
                    state.Size ??= state.Position;
                    break;
                }

                if (status is < 200 or >= 300)
                {
                    throw new YandexMusicApiException(response.StatusCode, null, null);
                }

                var size = ParseResponseSize(response, state.Position);
                if (size is null)
                {
                    throw new YandexMusicException("Server did not report the file size.");
                }

                state.SetSize(size.Value);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (YandexMusicApiException ex) when (IsRejectionStatus(ex.StatusCode))
            {
                if (!HandleRejection(state))
                {
                    throw;
                }
            }
            catch (Exception ex) when (ex is IOException or HttpRequestException)
            {
                if (!ScheduleRetry(state))
                {
                    throw;
                }
            }
        }

        return state.Size ?? 0;
    }

    private async Task StreamAttemptAsync(StreamingState state, Stream destination, byte[] buffer, CancellationToken cancellationToken)
    {
        if (state.LinkExpired)
        {
            await RenewLinkAsync(state, cancellationToken).ConfigureAwait(false);
        }

        using var request = CreateRangeRequest(state.CurrentUrl, state.Position);
        using var response = await _connection
            .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);

        var status = (int)response.StatusCode;
        if (status == (int)HttpStatusCode.RequestedRangeNotSatisfiable)
        {
            if (state.Size is { } knownSize)
            {
                throw new YandexMusicException($"Server rejected range from {state.Position} of {knownSize} bytes.");
            }

            state.Size = state.Position;
            return;
        }

        if (status is < 200 or >= 300)
        {
            throw new YandexMusicApiException(response.StatusCode, null, null);
        }

        var size = ParseResponseSize(response, state.Position);
        if (size is not null)
        {
            state.SetSize(size.Value);
        }

        var source = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        await using (source.ConfigureAwait(false))
        {
            int read;
            while ((read = await source.ReadAsync(buffer.AsMemory(0, StreamBlockSize), cancellationToken).ConfigureAwait(false)) > 0)
            {
                state.OnBlockRead(read);
                state.Decryptor?.Transform(buffer.AsSpan(0, read));
                await destination.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
            }
        }

        if (state.Size is { } totalSize && state.Position < totalSize)
        {
            throw new IOException($"Connection closed at {state.Position} of {totalSize} bytes.");
        }

        state.Size ??= state.Position;
    }

    private static HttpRequestMessage CreateRangeRequest(string url, long position)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.TryAddWithoutValidation("Range", $"bytes={position}-");
        request.Headers.TryAddWithoutValidation("Accept-Encoding", "identity");
        return request;
    }

    private static long? ParseResponseSize(HttpResponseMessage response, long position)
    {
        var status = (int)response.StatusCode;
        if (status == (int)HttpStatusCode.OK)
        {
            if (position != 0)
            {
                throw new YandexMusicException($"Server ignored Range header: expected status 206, got {status}.");
            }

            return response.Content.Headers.ContentLength;
        }

        if (status != (int)HttpStatusCode.PartialContent)
        {
            throw new YandexMusicException($"Server ignored Range header: expected status 206, got {status}.");
        }

        var contentRange = response.Content.Headers.ContentRange;
        if (contentRange is not { HasRange: true, HasLength: true }
            || contentRange.From != position
            || contentRange.Length is not { } length)
        {
            var raw = response.Content.Headers.TryGetValues("Content-Range", out var values)
                ? string.Join(',', values)
                : null;
            throw new YandexMusicException($"Unexpected Content-Range for start {position}: {raw}.");
        }

        return contentRange.Length;
    }

    private async Task RenewLinkAsync(StreamingState state, CancellationToken cancellationToken)
    {
        var info = await GetFileInfoAsync(
                state.TrackId,
                state.Quality,
                [state.Codec],
                state.Transport,
                cancellationToken)
            .ConfigureAwait(false);
        var replacement = info?.DownloadInfo;
        if (replacement is null
            || !string.Equals(replacement.Codec, state.Codec, StringComparison.OrdinalIgnoreCase)
            || replacement.Bitrate != state.Bitrate)
        {
            throw new YandexMusicException("Server did not return a new link for the same file.");
        }

        state.UpdateFromRenewed(replacement);
    }

    private static async Task DelayRetryAsync(StreamingState state, CancellationToken cancellationToken)
    {
        if (state.RetryDelay > TimeSpan.Zero)
        {
            var delay = state.RetryDelay;
            state.RetryDelay = TimeSpan.Zero;
            await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
        }
    }

    private static bool ScheduleRetry(StreamingState state)
    {
        if (state.TotalFailures >= MaxTotalStreamFailures)
        {
            return false;
        }

        state.TotalFailures++;
        if (state.Failures >= RetryDelays.Length)
        {
            return false;
        }

        state.RetryDelay = RetryDelays[state.Failures];
        state.Failures++;
        return true;
    }

    private static bool HandleRejection(StreamingState state)
    {
        if (state.TotalFailures >= MaxTotalStreamFailures)
        {
            return false;
        }

        state.TotalFailures++;
        state.RetryDelay = TimeSpan.Zero;

        var current = state.CurrentUrl;
        var remaining = state.Urls.Where(url => !string.Equals(url, current, StringComparison.Ordinal)).ToList();
        if (remaining.Count > 0)
        {
            state.ReplaceUrls(remaining);
            return true;
        }

        if (state.LinkRenewed)
        {
            return false;
        }

        state.LinkExpired = true;
        state.LinkRenewed = true;
        return true;
    }

    private static bool IsRejectionStatus(HttpStatusCode statusCode)
        => statusCode is HttpStatusCode.BadRequest
            or HttpStatusCode.Unauthorized
            or HttpStatusCode.Forbidden
            or HttpStatusCode.NotFound;

    private sealed class StreamingState : IDisposable
    {
        private readonly List<string> _urls;
        private readonly bool _withDecryptor;

        private StreamingState(TrackFileDownloadInfo file, long startByte, List<string> urls, bool withDecryptor)
        {
            TrackId = file.TrackId;
            Quality = file.Quality;
            Codec = file.Codec;
            Bitrate = file.Bitrate;
            Transport = file.Transport;
            _urls = urls;
            _withDecryptor = withDecryptor;
            Position = startByte;
            Decryptor = withDecryptor && file.IsEncrypted ? new AesCtrDecryptor(file.Key!, startByte) : null;
        }

        public string TrackId { get; }

        public string Quality { get; }

        public string Codec { get; }

        public int Bitrate { get; }

        public string Transport { get; }

        public long Position { get; set; }

        public long? Size { get; set; }

        public int Failures { get; set; }

        public int TotalFailures { get; set; }

        public bool LinkExpired { get; set; }

        public bool LinkRenewed { get; set; }

        public TimeSpan RetryDelay { get; set; }

        public AesCtrDecryptor? Decryptor { get; private set; }

        public IReadOnlyList<string> Urls => _urls;

        public string CurrentUrl => _urls[Failures % _urls.Count];

        public bool IsFinished => Size is { } size && Position >= size;

        public static StreamingState Create(TrackFileDownloadInfo file, long startByte, bool withDecryptor)
        {
            var urls = CollectUrls(file);
            if (urls.Count == 0)
            {
                throw new YandexMusicException($"Server did not return links to the file of track {file.TrackId}.");
            }

            return new StreamingState(file, startByte, urls, withDecryptor);
        }

        public void SetSize(long size)
        {
            if (Size is { } existing && existing != size)
            {
                throw new YandexMusicException($"File has changed during streaming: size was {existing}, now {size}.");
            }

            Size = size;
        }

        public void OnBlockRead(int count)
        {
            Position += count;
            Failures = 0;
            RetryDelay = TimeSpan.Zero;
            LinkRenewed = false;
        }

        public void ReplaceUrls(List<string> urls)
        {
            _urls.Clear();
            _urls.AddRange(urls);
        }

        public void UpdateFromRenewed(TrackFileDownloadInfo replacement)
        {
            var urls = CollectUrls(replacement);
            if (urls.Count == 0)
            {
                throw new YandexMusicException($"Server did not return links to the file of track {TrackId}.");
            }

            ReplaceUrls(urls);
            LinkExpired = false;
            Decryptor?.Dispose();
            Decryptor = null;
            if (_withDecryptor && replacement.IsEncrypted)
            {
                Decryptor = new AesCtrDecryptor(replacement.Key!, Position);
            }
        }

        public void Dispose() => Decryptor?.Dispose();

        private static List<string> CollectUrls(TrackFileDownloadInfo file)
        {
            var found = new List<string>();
            Add(file.Url);
            foreach (var url in file.Urls)
            {
                Add(url);
            }

            return found;

            void Add(string? candidate)
            {
                if (!string.IsNullOrEmpty(candidate) && !found.Contains(candidate, StringComparer.Ordinal))
                {
                    found.Add(candidate);
                }
            }
        }
    }
}
