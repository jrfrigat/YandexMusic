using System.Globalization;
using System.Text.Json;
using YandexMusic.Http;
using YandexMusic.Models;
using YandexMusic.Models.Tracks;
using YandexMusic.Serialization;

namespace YandexMusic.Endpoints;

/// <summary>Additional track endpoints: batch and v2 file info, availability, plays, lyrics views and v2 tracks.</summary>
internal sealed partial class TracksClient
{
    /// <inheritdoc />
    public async Task<FileInfoBatch?> GetFileInfoBatchAsync(
        IEnumerable<string> trackIds,
        string quality = "lossless",
        IEnumerable<string>? codecs = null,
        string transport = "raw",
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(trackIds);
        ArgumentException.ThrowIfNullOrWhiteSpace(quality);
        ArgumentException.ThrowIfNullOrWhiteSpace(transport);

        var joined = string.Join(',', trackIds);
        if (joined.Length == 0)
        {
            return new FileInfoBatch { DownloadInfos = [] };
        }

        var codecList = ResolveCodecs(codecs);
        var url = BuildFileInfoUrl("/get-file-info/batch", "trackIds", joined, quality, codecList, transport);
        return await _connection
            .GetAsync<FileInfoBatch>(url, DesktopClientHeaders, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public Task<TrackFileDownloadInfo?> GetFileInfoV2Async(
        string trackId,
        string quality = "lossless",
        IEnumerable<string>? codecs = null,
        string transport = "raw",
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(trackId);
        ArgumentException.ThrowIfNullOrWhiteSpace(quality);
        ArgumentException.ThrowIfNullOrWhiteSpace(transport);

        var codecList = ResolveCodecs(codecs);
        var url = BuildFileInfoUrl("/resources/v2/file-info", "trackId", trackId, quality, codecList, transport);
        return _connection.GetAsync<TrackFileDownloadInfo>(url, DesktopClientHeaders, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<FileInfoBatch?> GetFileInfoV2BatchAsync(
        IEnumerable<string> trackIds,
        string quality = "lossless",
        IEnumerable<string>? codecs = null,
        string transport = "raw",
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(trackIds);
        ArgumentException.ThrowIfNullOrWhiteSpace(quality);
        ArgumentException.ThrowIfNullOrWhiteSpace(transport);

        var joined = string.Join(',', trackIds);
        if (joined.Length == 0)
        {
            return new FileInfoBatch { FileInfos = [] };
        }

        var codecList = ResolveCodecs(codecs);
        var url = BuildFileInfoUrl("/resources/v2/file-info/batch", "trackIds", joined, quality, codecList, transport);
        return await _connection
            .GetAsync<FileInfoBatch>(url, DesktopClientHeaders, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public Task<TracksAvailability?> GetAvailabilityAsync(IEnumerable<string> trackIds, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(trackIds);

        var ids = string.Join(',', trackIds);
        return _connection.PostAsync<TracksAvailability>(
            $"/availability/tracks?trackIds={Uri.EscapeDataString(ids)}",
            null,
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<TracksAvailability?> SyncAvailabilityAsync(IReadOnlyList<TrackAvailability> tracks, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(tracks);

        using var content = JsonBody.FromObject(writer =>
        {
            writer.WritePropertyName("tracks");
            writer.WriteStartArray();
            foreach (var track in tracks)
            {
                ArgumentNullException.ThrowIfNull(track);
                writer.WriteStartObject();
                if (!string.IsNullOrEmpty(track.TrackId))
                {
                    writer.WriteString("trackId", track.TrackId);
                }

                if (track.Available is { } available)
                {
                    writer.WriteBoolean("available", available);
                }

                writer.WriteEndObject();
            }

            writer.WriteEndArray();
        });

        return _connection.PostAsync<TracksAvailability>("/availability/tracks/sync", content, cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> SendPlaysAsync(Play play, DateTimeOffset? clientNow = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(play);
        return SendPlaysAsync([play], clientNow, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> SendPlaysAsync(IEnumerable<Play> plays, DateTimeOffset? clientNow = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(plays);

        var now = JsonBody.FormatTimestamp(clientNow);
        var events = plays.ToList();
        foreach (var play in events)
        {
            ArgumentNullException.ThrowIfNull(play);
        }

        using var content = JsonBody.FromObject(writer =>
        {
            writer.WritePropertyName("plays");
            writer.WriteStartArray();
            foreach (var play in events)
            {
                var element = JsonSerializer.SerializeToElement(play, YandexMusicJson.TypeInfo<Play>());
                WriteObjectWithDefaults(writer, element, ("timestamp", now));
            }

            writer.WriteEndArray();
        });

        _ = await _connection
            .PostAsync<JsonElement>($"/plays?clientNow={Uri.EscapeDataString(now)}", content, cancellationToken)
            .ConfigureAwait(false);
        return true;
    }

    /// <inheritdoc />
    public Task<LyricViewsStatus?> SendLyricViewsAsync(LyricView view, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(view);
        return SendLyricViewsAsync([view], cancellationToken);
    }

    /// <inheritdoc />
    public Task<LyricViewsStatus?> SendLyricViewsAsync(IEnumerable<LyricView> views, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(views);
        var items = views.ToList();
        foreach (var view in items)
        {
            ArgumentNullException.ThrowIfNull(view);
        }

        using var content = JsonBody.FromObject(writer =>
        {
            writer.WritePropertyName("lyricViews");
            writer.WriteStartArray();
            foreach (var view in items)
            {
                JsonSerializer.Serialize(writer, view, YandexMusicJson.TypeInfo<LyricView>());
            }

            writer.WriteEndArray();
        });

        return _connection.PostAsync<LyricViewsStatus>("/lyric-views", content, cancellationToken);
    }

    /// <inheritdoc />
    public Task<TrackV2?> GetV2Async(string trackId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(trackId);
        return _connection.GetAsync<TrackV2>($"/tracks/v2/tracks/{Uri.EscapeDataString(trackId)}", cancellationToken);
    }

    /// <inheritdoc />
    public Task<TracksV2?> GetManyV2Async(IEnumerable<string> trackIds, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(trackIds);
        var ids = trackIds.ToList();

        using var content = JsonBody.FromObject(writer =>
        {
            writer.WritePropertyName("trackIds");
            writer.WriteStartArray();
            foreach (var id in ids)
            {
                writer.WriteStringValue(id);
            }

            writer.WriteEndArray();
        });

        return _connection.PutAsync<TracksV2>("/tracks/v2/tracks/get-batch", content, cancellationToken);
    }

    /// <inheritdoc />
    public Task<TrackSimilarEntities?> GetSimilarEntitiesAsync(string trackId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(trackId);
        return _connection.GetAsync<TrackSimilarEntities>(
            $"/tracks/{Uri.EscapeDataString(trackId)}/similar-entities",
            cancellationToken);
    }

    private static List<string> ResolveCodecs(IEnumerable<string>? codecs)
    {
        var codecList = codecs?.Where(c => !string.IsNullOrWhiteSpace(c)).ToList();
        return codecList is { Count: > 0 } ? codecList : [.. FileInfoCodecs];
    }

    private static string BuildFileInfoUrl(
        string path,
        string idParameter,
        string idValue,
        string quality,
        IReadOnlyList<string> codecs,
        string transport)
    {
        var signature = TrackRequestSigner.SignFileInfo(idValue, quality, codecs, transport);
        return
            $"{path}?ts={signature.Timestamp.ToString(CultureInfo.InvariantCulture)}" +
            $"&{idParameter}={Uri.EscapeDataString(idValue)}" +
            $"&quality={Uri.EscapeDataString(quality)}" +
            $"&codecs={Uri.EscapeDataString(string.Join(',', codecs))}" +
            $"&transports={Uri.EscapeDataString(transport)}" +
            $"&sign={Uri.EscapeDataString(signature.Value)}";
    }

    private static void WriteObjectWithDefaults(Utf8JsonWriter writer, JsonElement element, params (string Name, string Value)[] defaults)
    {
        writer.WriteStartObject();
        foreach (var (name, value) in defaults)
        {
            if (!element.TryGetProperty(name, out _))
            {
                writer.WriteString(name, value);
            }
        }

        foreach (var property in element.EnumerateObject())
        {
            property.WriteTo(writer);
        }

        writer.WriteEndObject();
    }
}
