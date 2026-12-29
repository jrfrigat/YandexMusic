using System.Text.Json;
using YandexMusic.Endpoints;
using YandexMusic.Http;
using YandexMusic.Models.StreamProgress;
using YandexMusic.Models.TrackFilters;
using YandexMusic.Models.Ugc;
using YandexMusic.Serialization;
using YandexMusic.Tests.Infrastructure;
using Xunit;

namespace YandexMusic.Tests;

/// <summary>Verifies the streams progress, track filters and UGC endpoints.</summary>
public sealed class StreamsProgressAndUgcTests
{
    [Fact]
    public async Task Sync_UsesFirstTimestampAndEmptyStreamsByDefault()
    {
        var connection = new RecordingConnection();
        var client = new StreamsProgressClient(connection);

        await client.SyncAsync();

        Assert.Equal(HttpMethod.Post, connection.Method);
        Assert.Equal("/streams/progress/sync", connection.Url);
        using var body = JsonDocument.Parse(connection.Body!);
        Assert.Equal("1970-01-01T00:00:00.000Z", body.RootElement.GetProperty("lastSyncTimestamp").GetString());
        Assert.Equal(0, body.RootElement.GetProperty("trackStreams").GetArrayLength());

        await client.SyncAsync(
            "2024-01-01T00:00:00.000Z",
            [new TrackStream { TrackId = "1", PositionSec = 12.5, TrackLengthSec = 100, Finished = false }]);
        using var body2 = JsonDocument.Parse(connection.Body!);
        var stream = body2.RootElement.GetProperty("trackStreams")[0];
        Assert.Equal("1", stream.GetProperty("trackId").GetString());
        Assert.Equal(12.5, stream.GetProperty("positionSec").GetDouble());
        Assert.Equal(100, stream.GetProperty("trackLengthSec").GetDouble());
        Assert.False(stream.GetProperty("finished").GetBoolean());
    }

    [Fact]
    public async Task SaveCurrent_SendsQueryParametersAndTimestamp()
    {
        var connection = new RecordingConnection();
        var timestamp = new DateTimeOffset(2024, 1, 2, 3, 4, 5, 678, TimeSpan.Zero);

        Assert.True(await new StreamsProgressClient(connection).SaveCurrentAsync("track-1", 12.5, 100.25, finished: true, timestamp));

        Assert.Equal(HttpMethod.Post, connection.Method);
        Assert.Equal(
            "/streams/progress/save-current?trackId=track-1&positionSec=12.5&trackLengthSec=100.25&finished=true&timestamp=2024-01-02T03%3A04%3A05.678Z",
            connection.Url);
        Assert.Null(connection.Body);
    }

    [Fact]
    public async Task MarkActions_SendTrackOrAlbumInQuery()
    {
        var connection = new RecordingConnection();
        var client = new StreamsProgressClient(connection);

        Assert.True(await client.MarkFinishedAsync("t1"));
        Assert.Equal("/streams/progress/mark-finished?trackId=t1", connection.Url);

        Assert.True(await client.MarkUnfinishedAsync("t2"));
        Assert.Equal("/streams/progress/mark-unfinished?trackId=t2", connection.Url);

        Assert.True(await client.MarkAlbumFinishedAsync("a1"));
        Assert.Equal("/streams/progress/mark-album-finished?albumId=a1", connection.Url);

        Assert.True(await client.MarkAlbumUnfinishedAsync("a2"));
        Assert.Equal("/streams/progress/mark-album-unfinished?albumId=a2", connection.Url);
        Assert.Equal(HttpMethod.Post, connection.Method);
    }

    [Fact]
    public async Task TrackFilters_GetAndGetForTracks()
    {
        var connection = new RecordingConnection();
        var client = new TrackFiltersClient(connection);

        await client.GetAsync("f1");
        Assert.Equal(HttpMethod.Get, connection.Method);
        Assert.Equal("/filters/f1", connection.Url);

        await client.GetForTracksAsync(["1", "2"]);
        Assert.Equal(HttpMethod.Post, connection.Method);
        Assert.Equal("/filters/tracks", connection.Url);
        using var body = JsonDocument.Parse(connection.Body!);
        Assert.Equal(["1", "2"], body.RootElement.GetProperty("trackIds").EnumerateArray().Select(e => e.GetString()!).ToArray());
    }

    [Fact]
    public async Task UgcUploadUrl_SendsQueryAndParsesTarget()
    {
        var connection = new RecordingConnection
        {
            NextResult = JsonDocument.Parse("""{"postTarget":"https://upload.example/target","ugcTrackId":"track-1"}""").RootElement.Clone(),
        };

        var upload = await new UgcClient(connection).GetUploadUrlAsync("user", "my song.mp3", "5", "private");

        Assert.Equal(HttpMethod.Post, connection.Method);
        Assert.Equal(
            "/loader/upload-url?uid=user&playlist-id=user%3A5&path=my%20song.mp3&visibility=private",
            connection.Url);
        Assert.Equal("https://upload.example/target", upload!.PostTarget);
        Assert.Equal("track-1", upload.UgcTrackId);
    }

    [Fact]
    public async Task UgcUploadUrl_StringResultThrowsLibraryException()
    {
        var connection = new RecordingConnection
        {
            NextResult = JsonDocument.Parse("\"TOO_MANY_FILES\"").RootElement.Clone(),
        };

        var ex = await Assert.ThrowsAsync<YandexMusicException>(
            () => new UgcClient(connection).GetUploadUrlAsync("user", "a.mp3", "5"));

        Assert.Contains("TOO_MANY_FILES", ex.Message);
    }

    [Fact]
    public async Task UgcUploadFile_PostsMultipartWithoutAuthorization()
    {
        var connection = new RecordingConnection();
        await using var audio = new MemoryStream([1, 2, 3, 4]);

        var result = await new UgcClient(connection).UploadFileAsync(
            new UgcUpload { PostTarget = "https://upload.example/target" },
            audio,
            "song.mp3");

        Assert.True(result);
        Assert.Equal(HttpMethod.Post, connection.Method);
        Assert.Equal("https://upload.example/target", connection.Url);
        Assert.Equal("file", connection.UploadField);
        Assert.Equal("song.mp3", connection.UploadFileName);
        Assert.False(connection.UploadWithAuthorization);
        Assert.Equal(new byte[] { 1, 2, 3, 4 }, connection.UploadContent);
    }

    [Fact]
    public async Task UgcTrackChange_PostsJson()
    {
        var connection = new RecordingConnection();

        var result = await new UgcClient(connection).ChangeTrackAsync("t1", "Artist", "Title");

        Assert.True(result);
        Assert.Equal(HttpMethod.Post, connection.Method);
        Assert.Equal("/ugc/tracks/t1/change", connection.Url);
        using var body = JsonDocument.Parse(connection.Body!);
        Assert.Equal("Artist", body.RootElement.GetProperty("artist").GetString());
        Assert.Equal("Title", body.RootElement.GetProperty("title").GetString());
    }

    [Fact]
    public void Models_Deserialize()
    {
        const string progressJson =
            """
            { "result": { "lastSyncTimestamp": "2024-01-01T00:00:00.000Z",
              "trackStreams": [ { "trackId": 5, "positionSec": 0.5, "trackLengthSec": 10, "finished": true, "timestamp": "t" } ] } }
            """;
        var progress = JsonSerializer.Deserialize(progressJson, YandexMusicJson.TypeInfo<ApiResponse<StreamsProgress>>())!.Result!;
        Assert.Equal("2024-01-01T00:00:00.000Z", progress.LastSyncTimestamp);
        Assert.Equal("5", progress.TrackStreams![0].TrackId);
        Assert.True(progress.TrackStreams[0].Finished);

        const string filtersJson =
            """
            { "result": { "filters": [ { "id": "f1", "name": "F", "tracks": ["1"] } ] } }
            """;
        var filters = JsonSerializer.Deserialize(filtersJson, YandexMusicJson.TypeInfo<ApiResponse<TrackFilters>>())!.Result!;
        Assert.Equal("F", filters.Filters![0].Name);

        const string uploadJson =
            """
            { "result": { "postTarget": "https://u", "pollResult": "ok", "ugcTrackId": "id" } }
            """;
        var upload = JsonSerializer.Deserialize(uploadJson, YandexMusicJson.TypeInfo<ApiResponse<UgcUpload>>())!.Result!;
        Assert.Equal("https://u", upload.PostTarget);
    }
}
