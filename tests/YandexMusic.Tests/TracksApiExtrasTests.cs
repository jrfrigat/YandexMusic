using System.Net;
using System.Text;
using System.Text.Json;
using YandexMusic.Authentication;
using YandexMusic.Endpoints;
using YandexMusic.Http;
using YandexMusic.Models;
using YandexMusic.Models.Tracks;
using YandexMusic.Serialization;
using YandexMusic.Tests.Infrastructure;
using Xunit;

namespace YandexMusic.Tests;

/// <summary>
/// Verifies the extended track endpoints: batch and v2 file info, availability, plays and lyrics
/// views, shortened v2 tracks, similar entities, ranged streaming and offset decryption.
/// </summary>
public sealed class TracksApiExtrasTests
{
    [Fact]
    public async Task FileInfoBatch_SignsJoinedIdsAndSendsDesktopHeader()
    {
        var connection = new RecordingConnection();

        await new TracksClient(connection).GetFileInfoBatchAsync(["1", "2"], "hq", ["mp3"], "raw");

        Assert.Equal(HttpMethod.Get, connection.Method);
        Assert.StartsWith("/get-file-info/batch?", connection.Url);
        var query = ParseQuery(connection.Url!);
        Assert.Equal("1,2", query["trackIds"]);
        Assert.Equal("hq", query["quality"]);
        Assert.Equal("mp3", query["codecs"]);
        Assert.Equal("raw", query["transports"]);
        var timestamp = long.Parse(query["ts"], System.Globalization.CultureInfo.InvariantCulture);
        var expected = TrackRequestSigner.SignFileInfo("1,2", "hq", ["mp3"], "raw", timestamp);
        Assert.Equal(expected.Value, query["sign"]);
        Assert.Equal(TrackRequestSigner.DesktopClientHeader, connection.Headers!["X-Yandex-Music-Client"]);
    }

    [Fact]
    public async Task FileInfoV2_UsesTheV2RouteAndReturnsTheRenditionDirectly()
    {
        var connection = new RecordingConnection
        {
            NextResult = new TrackFileDownloadInfo { TrackId = "42", Codec = "flac", Quality = "lossless", Transport = "raw", Url = "https://file" },
        };

        var file = await new TracksClient(connection).GetFileInfoV2Async("42", "lossless", ["flac"], "raw");

        Assert.Equal(HttpMethod.Get, connection.Method);
        Assert.StartsWith("/resources/v2/file-info?", connection.Url);
        Assert.Contains("&trackId=42&quality=lossless&codecs=flac&transports=raw&sign=", connection.Url);
        Assert.Equal(TrackRequestSigner.DesktopClientHeader, connection.Headers!["X-Yandex-Music-Client"]);
        Assert.Equal("https://file", file!.Url);
    }

    [Fact]
    public async Task FileInfoV2Batch_UsesTheV2BatchRoute()
    {
        var connection = new RecordingConnection
        {
            NextResult = new FileInfoBatch { FileInfos = [new TrackFileDownloadInfo { TrackId = "1", Url = "https://file" }] },
        };

        var batch = await new TracksClient(connection).GetFileInfoV2BatchAsync(["1", "2"]);

        Assert.Equal(HttpMethod.Get, connection.Method);
        Assert.StartsWith("/resources/v2/file-info/batch?", connection.Url);
        Assert.Contains("&trackIds=1%2C2&", connection.Url);
        Assert.Single(batch!.FileInfos!);
    }

    [Fact]
    public async Task Availability_PostsIdsInQueryAndSyncSendsJson()
    {
        var connection = new RecordingConnection();
        var tracks = new TracksClient(connection);

        await tracks.GetAvailabilityAsync(["1", "2"]);
        Assert.Equal(HttpMethod.Post, connection.Method);
        Assert.Equal("/availability/tracks?trackIds=1%2C2", connection.Url);
        Assert.Null(connection.Body);

        await tracks.SyncAvailabilityAsync([new TrackAvailability { TrackId = "1", Available = true }, new TrackAvailability { TrackId = "2" }]);
        Assert.Equal(HttpMethod.Post, connection.Method);
        Assert.Equal("/availability/tracks/sync", connection.Url);
        using var body = JsonDocument.Parse(connection.Body!);
        var items = body.RootElement.GetProperty("tracks");
        Assert.Equal(2, items.GetArrayLength());
        Assert.Equal("1", items[0].GetProperty("trackId").GetString());
        Assert.True(items[0].GetProperty("available").GetBoolean());
        Assert.False(items[1].TryGetProperty("available", out _));
    }

    [Fact]
    public async Task Plays_SendsClientNowInQueryAndEventDefaultsInBody()
    {
        var connection = new RecordingConnection();
        var now = new DateTimeOffset(2024, 1, 2, 3, 4, 5, 678, TimeSpan.Zero);

        await new TracksClient(connection).SendPlaysAsync(
            [new Play { From = "search", PlayId = "p1", TrackId = "1" }],
            now);

        Assert.Equal(HttpMethod.Post, connection.Method);
        Assert.Equal("/plays?clientNow=2024-01-02T03%3A04%3A05.678Z", connection.Url);
        using var body = JsonDocument.Parse(connection.Body!);
        var play = body.RootElement.GetProperty("plays")[0];
        Assert.Equal("2024-01-02T03:04:05.678Z", play.GetProperty("timestamp").GetString());
        Assert.Equal("search", play.GetProperty("from").GetString());
        Assert.Equal("p1", play.GetProperty("playId").GetString());
        Assert.Equal("1", play.GetProperty("trackId").GetString());
        Assert.False(play.TryGetProperty("albumId", out _));
    }

    [Fact]
    public async Task Plays_ExplicitTimestampIsKept()
    {
        var connection = new RecordingConnection();
        await new TracksClient(connection).SendPlaysAsync(new Play { From = "album", PlayId = "p2", Timestamp = "2024-05-06T07:08:09.000Z" });

        using var body = JsonDocument.Parse(connection.Body!);
        Assert.Equal("2024-05-06T07:08:09.000Z", body.RootElement.GetProperty("plays")[0].GetProperty("timestamp").GetString());
    }

    [Fact]
    public async Task LyricViews_SendsTheModelList()
    {
        var connection = new RecordingConnection { NextResult = new LyricViewsStatus { Status = "ok" } };

        var status = await new TracksClient(connection).SendLyricViewsAsync(
            [new LyricView { Id = "view-1", TrackId = "7", LyricId = 99, LyricFormat = "TEXT" }]);

        Assert.Equal("ok", status!.Status);
        Assert.Equal(HttpMethod.Post, connection.Method);
        Assert.Equal("/lyric-views", connection.Url);
        using var body = JsonDocument.Parse(connection.Body!);
        var view = body.RootElement.GetProperty("lyricViews")[0];
        Assert.Equal("view-1", view.GetProperty("id").GetString());
        Assert.Equal("7", view.GetProperty("trackId").GetString());
        Assert.Equal(99, view.GetProperty("lyricId").GetInt64());
        Assert.Equal("TEXT", view.GetProperty("lyricFormat").GetString());
        Assert.False(view.TryGetProperty("majorId", out _));
    }

    [Fact]
    public async Task TrackV2_GetAndBatchUseTheV2Routes()
    {
        var connection = new RecordingConnection();
        var tracks = new TracksClient(connection);

        await tracks.GetV2Async("42");
        Assert.Equal(HttpMethod.Get, connection.Method);
        Assert.Equal("/tracks/v2/tracks/42", connection.Url);

        await tracks.GetManyV2Async(["1", "2"]);
        Assert.Equal(HttpMethod.Put, connection.Method);
        Assert.Equal("/tracks/v2/tracks/get-batch", connection.Url);
        using var body = JsonDocument.Parse(connection.Body!);
        Assert.Equal(["1", "2"], body.RootElement.GetProperty("trackIds").EnumerateArray().Select(e => e.GetString()!).ToArray());
    }

    [Fact]
    public async Task SimilarEntities_UsesTheTrackPath()
    {
        var connection = new RecordingConnection();
        await new TracksClient(connection).GetSimilarEntitiesAsync("42");
        Assert.Equal("/tracks/42/similar-entities", connection.Url);
        Assert.Equal(HttpMethod.Get, connection.Method);
    }

    [Fact]
    public void Models_Deserialize()
    {
        const string batchJson =
            """
            { "result": { "downloadInfos": [ { "trackId": "1", "quality": "hq", "codec": "mp3", "bitrate": 320,
              "transport": "raw", "url": "https://u", "urls": [], "r128": { "i": -1, "tp": 0 } } ] } }
            """;
        var batch = JsonSerializer.Deserialize(batchJson, YandexMusicJson.TypeInfo<ApiResponse<FileInfoBatch>>())!.Result!;
        Assert.Equal("1", batch.DownloadInfos![0].TrackId);

        const string trackJson =
            """
            { "result": { "id": 5, "title": "Song", "durationMs": 1000, "playable": true,
              "album": { "id": "2", "title": "Alb" }, "artists": [ { "id": 9, "name": "A" } ] } }
            """;
        var track = JsonSerializer.Deserialize(trackJson, YandexMusicJson.TypeInfo<ApiResponse<TrackV2>>())!.Result!;
        Assert.Equal("5", track.Id);
        Assert.Equal("2", track.Album!.Id);
        Assert.Equal("A", track.Artists![0].Name);

        const string availabilityJson =
            """
            { "result": { "availabilities": [ { "trackId": 10, "available": false } ] } }
            """;
        var availability = JsonSerializer.Deserialize(availabilityJson, YandexMusicJson.TypeInfo<ApiResponse<TracksAvailability>>())!.Result!;
        Assert.Equal("10", availability.Availabilities![0].TrackId);
        Assert.False(availability.Availabilities[0].Available);

        const string entitiesJson =
            """
            { "result": { "items": [ { "type": "wave_agent_item", "data": { "artist": { "id": 3, "name": "Artist" } } } ] } }
            """;
        var entities = JsonSerializer.Deserialize(entitiesJson, YandexMusicJson.TypeInfo<ApiResponse<TrackSimilarEntities>>())!.Result!;
        Assert.Equal("Artist", entities.Items![0].Data!.Artist!.Name);
    }

    [Theory]
    [InlineData(0, 37)]
    [InlineData(16, 37)]
    [InlineData(15, 500)]
    [InlineData(7, 16)]
    public void Decryptor_AtOffset_MatchesTheSameSliceOfTheWholeDecryption(int offset, int length)
    {
        const string key = "000102030405060708090a0b0c0d0e0f";
        var plain = new byte[1000];
        for (var i = 0; i < plain.Length; i++)
        {
            plain[i] = (byte)((i * 11) + 5);
        }

        var whole = (byte[])plain.Clone();
        using (var decryptor = new AesCtrDecryptor(key))
        {
            decryptor.Transform(whole);
        }

        // AES-CTR is symmetric: transform the same plaintext twice to get it back.
        using (var decryptor = new AesCtrDecryptor(key, offset))
        {
            decryptor.Transform(whole.AsSpan(offset, length));
        }

        Assert.Equal(plain.AsSpan(offset, length).ToArray(), whole.AsSpan(offset, length).ToArray());
    }

    [Fact]
    public async Task Stream_SendsRangeHeadersAndWritesTheFile()
    {
        using var handler = new RangeHandler(
            () => new HttpResponseMessage(HttpStatusCode.PartialContent)
            {
                Content = new ByteArrayContent(Encoding.ASCII.GetBytes("0123456789")),
            });
        handler.SetContentRangeFirst(0, 9, 10);

        var connection = CreateConnection(handler);
        var destination = new MemoryStream();
        var file = CreateFile();

        await new TracksClient(connection).StreamAsync(file, destination, startByte: 0);

        Assert.Equal("0123456789", Encoding.ASCII.GetString(destination.ToArray()));
        var request = handler.Requests[0];
        Assert.Equal("bytes=0-", request.Range);
        Assert.Equal(["identity"], request.AcceptEncoding);
    }

    [Fact]
    public async Task Stream_ResumesFromTheNextByteAfterADrop()
    {
        using var handler = new RangeHandler(
            () => new HttpResponseMessage(HttpStatusCode.PartialContent)
            {
                Content = new StreamContent(new FailingStream(Encoding.ASCII.GetBytes("0123456789"), failAfter: 4, failOnFirstRead: false)),
            },
            () => new HttpResponseMessage(HttpStatusCode.PartialContent)
            {
                Content = new ByteArrayContent(Encoding.ASCII.GetBytes("456789")),
            });
        handler.SetContentRangeFirst(0, 9, 10);
        handler.SetContentRangeSecond(4, 9, 10);

        var connection = CreateConnection(handler);
        var destination = new MemoryStream();

        await new TracksClient(connection).StreamAsync(CreateFile(), destination, startByte: 0);

        Assert.Equal("0123456789", Encoding.ASCII.GetString(destination.ToArray()));
        Assert.Equal("bytes=0-", handler.Requests[0].Range);
        Assert.Equal("bytes=4-", handler.Requests[1].Range);
    }

    [Fact]
    public async Task Stream_ResumesFromAnOffsetAndDecrypts()
    {
        var plain = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19 };
        var cipher = (byte[])plain.Clone();
        using (var encryptor = new AesCtrDecryptor("000102030405060708090a0b0c0d0e0f"))
        {
            encryptor.Transform(cipher);
        }

        const int offset = 5;
        using var handler = new RangeHandler(() => new HttpResponseMessage(HttpStatusCode.PartialContent)
        {
            Content = new ByteArrayContent(cipher[offset..]),
        });
        handler.SetContentRangeFirst(offset, cipher.Length - 1, cipher.Length);

        var connection = CreateConnection(handler);
        var destination = new MemoryStream();
        var file = new TrackFileDownloadInfo
        {
            TrackId = "1",
            Quality = "lossless",
            Codec = "flac",
            Bitrate = 0,
            Transport = "encraw",
            Url = "https://cdn/file",
            Key = "000102030405060708090a0b0c0d0e0f",
        };

        await new TracksClient(connection).StreamAsync(file, destination, startByte: offset);

        Assert.Equal(plain[offset..], destination.ToArray());
        Assert.Equal("bytes=5-", handler.Requests[0].Range);
    }

    [Fact]
    public async Task GetSize_ReadsTheRangeHeaderWithoutDownloading()
    {
        using var handler = new RangeHandler(() => new HttpResponseMessage(HttpStatusCode.PartialContent)
        {
            Content = new ByteArrayContent([]),
        });
        handler.SetContentRangeFirst(0, 99, 100);

        var connection = CreateConnection(handler);
        var size = await new TracksClient(connection).GetSizeAsync(CreateFile());

        Assert.Equal(100, size);
        Assert.Equal("bytes=0-", handler.Requests[0].Range);
    }

    private static TrackFileDownloadInfo CreateFile() => new()
    {
        TrackId = "1",
        Quality = "hq",
        Codec = "mp3",
        Bitrate = 320,
        Transport = "raw",
        Url = "https://cdn/file",
    };

    private static YandexMusicConnection CreateConnection(HttpMessageHandler handler)
    {
        var http = new HttpClient(handler, disposeHandler: false)
        {
            BaseAddress = new Uri("https://api.music.yandex.net"),
        };
        return new YandexMusicConnection(http, new AuthSession("device-1"));
    }

    private static Dictionary<string, string> ParseQuery(string url)
    {
        var query = url[(url.IndexOf('?', StringComparison.Ordinal) + 1)..];
        return query.Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(pair => pair.Split('=', 2))
            .ToDictionary(parts => parts[0], parts => Uri.UnescapeDataString(parts.Length > 1 ? parts[1] : string.Empty));
    }

    private sealed class RangeHandler : HttpMessageHandler
    {
        private readonly Queue<Func<HttpResponseMessage>> _responses;
        private readonly List<(string? Range, string[] AcceptEncoding)> _requests = [];
        private (long From, long To, long Length)? _firstRange;
        private (long From, long To, long Length)? _secondRange;

        public RangeHandler(params Func<HttpResponseMessage>[] responses)
        {
            _responses = new Queue<Func<HttpResponseMessage>>(responses);
        }

        public List<(string? Range, string[] AcceptEncoding)> Requests => _requests;

        public void SetContentRangeFirst(long from, long to, long length) => _firstRange = (from, to, length);

        public void SetContentRangeSecond(long from, long to, long length) => _secondRange = (from, to, length);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            _requests.Add((
                request.Headers.TryGetValues("Range", out var range) ? string.Join(',', range) : null,
                request.Headers.TryGetValues("Accept-Encoding", out var encoding) ? encoding.ToArray() : []));
            var response = _responses.Dequeue()();
            var index = _requests.Count - 1;
            var contentRange = index == 0 ? _firstRange : _secondRange;
            if (contentRange is { } cr && response.StatusCode == HttpStatusCode.PartialContent)
            {
                response.Content.Headers.ContentRange = new System.Net.Http.Headers.ContentRangeHeaderValue(cr.From, cr.To, cr.Length);
            }

            return Task.FromResult(response);
        }
    }

    private sealed class FailingStream : Stream
    {
        private readonly byte[] _data;
        private readonly int _failAfter;
        private readonly bool _failOnFirstRead;
        private int _position;

        public FailingStream(byte[] data, int failAfter, bool failOnFirstRead)
        {
            _data = data;
            _failAfter = failAfter;
            _failOnFirstRead = failOnFirstRead;
        }

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => _data.Length;

        public override long Position { get => _position; set => throw new NotSupportedException(); }

        public override void Flush()
        {
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            if (_failOnFirstRead || _position >= _failAfter)
            {
                throw new IOException("Connection dropped.");
            }

            var available = Math.Min(count, _failAfter - _position);
            Array.Copy(_data, _position, buffer, offset, available);
            _position += available;
            return available;
        }

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (_failOnFirstRead || _position >= _failAfter)
            {
                throw new IOException("Connection dropped.");
            }

            var available = Math.Min(buffer.Length, _failAfter - _position);
            _data.AsSpan(_position, available).CopyTo(buffer.Span);
            _position += available;
            return ValueTask.FromResult(available);
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
