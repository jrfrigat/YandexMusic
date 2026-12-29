using System.Text.Json;
using YandexMusic.Endpoints;
using YandexMusic.Http;
using YandexMusic.Models;
using YandexMusic.Models.Radio;
using YandexMusic.Models.RadioRegions;
using YandexMusic.Models.WaveRooms;
using YandexMusic.Serialization;
using YandexMusic.Tests.Infrastructure;
using Xunit;

namespace YandexMusic.Tests;

/// <summary>
/// Verifies the radio session details, smart cache, wave collection, radio regions and wave room
/// endpoints: request shapes, JSON bodies and response models.
/// </summary>
public sealed class RadioWaveExtrasTests
{
    private static readonly JsonElement EmptyObject = CreateEmptyObject();

    [Fact]
    public async Task SessionInfo_BuildsTheIncludeWaveModelQuery()
    {
        var connection = new RecordingConnection { NextResult = new RotorSessionInfo { Id = "s-1" } };
        var sessions = new RadioSessionsClient(connection);

        var info = await sessions.GetSessionInfoAsync("s 1");

        Assert.Equal("/rotor/session/s%201?includeWaveModel=true", connection.Url);
        Assert.Equal("s-1", info!.Id);

        await sessions.GetSessionInfoAsync("s-1", includeWaveModel: false);
        Assert.Equal("/rotor/session/s-1?includeWaveModel=false", connection.Url);
    }

    [Fact]
    public async Task CacheRecommendation_SendsTrackGroupsAndStorageSizesAsJson()
    {
        var connection = new RecordingConnection
        {
            NextResult = new RotorCacheRecommendation { TracksToAdd = ["7"] },
        };

        var result = await new RadioSessionsClient(connection).CacheRecommendationAsync(
            [new RotorCachedTrack { Id = "10", Timestamp = 100 }],
            [new RotorCachedTrack { Id = "11", Timestamp = 101 }],
            [new RotorCachedTrack { Id = "12", Timestamp = 102 }],
            storageTotalSizeMb: 500,
            storageOccupiedSizeMb: 100,
            totalOccupiedSizeMb: 200,
            currentQuality: "hq");

        Assert.Equal("/rotor/get-cache-recommendation", connection.Url);
        Assert.Equal(HttpMethod.Post, connection.Method);
        Assert.Equal(
            """{"userCachedTracks":[{"id":"10","timestamp":100}],"autoCachedLikedTracks":[{"id":"11","timestamp":101}],"smartCachedTracks":[{"id":"12","timestamp":102}],"smartCacheStorageTotalSizeMb":500,"smartCacheStorageOccupiedSizeMb":100,"totalOccupiedSizeMb":200,"currentQuality":"hq"}""",
            connection.Body);
        Assert.Equal(["7"], result!.TracksToAdd);
    }

    [Fact]
    public async Task OfflineRecommender_SendsTheThreeTrackGroupsAsJson()
    {
        var connection = new RecordingConnection
        {
            NextResult = new RotorOfflineRecommender { OfflineRecommenderSource = [1, 2] },
        };

        var result = await new RadioSessionsClient(connection).OfflineRecommenderAsync(["1", "2"], ["3"], ["4"]);

        Assert.Equal("/rotor/get-offline-recommender", connection.Url);
        Assert.Equal(HttpMethod.Post, connection.Method);
        Assert.Equal(
            """{"autoCachedLikedTracks":["1","2"],"autoCachedRecommenderTracks":["3"],"userCachedTracks":["4"]}""",
            connection.Body);
        Assert.Equal([1, 2], result!.OfflineRecommenderSource);
    }

    [Fact]
    public void Deserializes_SessionInfoAndCacheRecommendation()
    {
        const string sessionJson =
            """
            { "result": { "id": "s1", "sessionType": "radio", "originalSeeds": ["a"],
              "acceptedSeeds": ["b"], "descriptionSeed": "c", "wave": { "name": "W" },
              "terminated": false, "incognito": true, "child": false, "allowExplicit": true,
              "createdAt": "2024-01-01T00:00:00Z", "lastAccess": "2024-01-02T00:00:00Z" } }
            """;
        var session = JsonSerializer.Deserialize(sessionJson, YandexMusicJson.TypeInfo<ApiResponse<RotorSessionInfo>>())!.Result!;

        Assert.Equal("radio", session.SessionType);
        Assert.Equal(["a"], session.OriginalSeeds);
        Assert.Equal(["b"], session.AcceptedSeeds);
        Assert.Equal("W", session.Wave!.Name);
        Assert.True(session.Incognito);
        Assert.True(session.AllowExplicit);
        Assert.Equal("2024-01-02T00:00:00Z", session.LastAccess);

        const string cacheJson =
            """
            { "result": { "tracksToAdd": ["1"], "tracksToDelete": ["2"],
              "downloadIntervals": [ { "start": "00", "end": "06", "timeZone": "UTC" } ],
              "nextRequestTime": 1700000000, "programData": [3, 4] } }
            """;
        var cache = JsonSerializer.Deserialize(cacheJson, YandexMusicJson.TypeInfo<ApiResponse<RotorCacheRecommendation>>())!.Result!;

        Assert.Equal(["1"], cache.TracksToAdd);
        Assert.Equal(["2"], cache.TracksToDelete);
        Assert.Equal("UTC", Assert.Single(cache.DownloadIntervals!).TimeZone);
        Assert.Equal(1700000000L, cache.NextRequestTime);
        Assert.Equal([3, 4], cache.ProgramData);
    }

    [Fact]
    public async Task CollectionWaves_BuildsQueryAndDeserializesItems()
    {
        var connection = new RecordingConnection
        {
            NextResult = new CollectionWaves
            {
                Content =
                [
                    new CollectionWaveItem
                    {
                        Type = "wave",
                        Data = new CollectionWaveData { Wave = new Wave { Name = "Rock" } },
                    },
                ],
                NextPageToken = "next",
            },
        };
        var wave = new WaveClient(connection);

        var page = await wave.CollectionWavesAsync("liked", 20, "p 1");

        Assert.Equal("/collection/v1/waves?filter=liked&size=20&pageToken=p%201", connection.Url);
        Assert.Equal("next", page!.NextPageToken);
        Assert.Equal("Rock", page.Content![0].Data!.Wave!.Name);

        await wave.CollectionWavesAsync();
        Assert.Equal("/collection/v1/waves", connection.Url);
    }

    [Fact]
    public async Task CollectionWaveLikeAndUnlike_SendTheWaveSeedsJson()
    {
        var connection = new RecordingConnection { NextResult = EmptyObject };
        var wave = new WaveClient(connection);

        Assert.True(await wave.LikeCollectionWaveAsync([["artist:12345"], ["genre:rock", "settingDiversity:discover"]]));
        Assert.Equal("/collection/v1/waves/like", connection.Url);
        Assert.Equal(HttpMethod.Post, connection.Method);
        Assert.Equal(
            """{"waves":[{"seeds":["artist:12345"]},{"seeds":["genre:rock","settingDiversity:discover"]}]}""",
            connection.Body);

        Assert.True(await wave.UnlikeCollectionWaveAsync([["genre:rock"]], "2020-01-02T03:04:05.678Z"));
        Assert.Equal("/collection/v1/waves/unlike", connection.Url);
        Assert.Equal(
            """{"waves":[{"seeds":["genre:rock"],"timestamp":"2020-01-02T03:04:05.678Z"}]}""",
            connection.Body);
    }

    [Fact]
    public async Task WavesBatch_PutsTheWaveIdsAndParsesErrors()
    {
        var connection = new RecordingConnection
        {
            NextResult = new WaveBatch
            {
                Waves = [new WaveBatchItem { WaveId = new WaveId { Seeds = ["genre:rock"] }, Wave = new SimilarEntityData() }],
                Errors = [new WaveBatchError { WaveId = new WaveId { Seeds = ["genre:unknown"] }, Error = "not found" }],
            },
        };

        var result = await new WaveClient(connection).GetWavesBatchAsync([["genre:rock"], ["genre:unknown"]]);

        Assert.Equal(HttpMethod.Put, connection.Method);
        Assert.Equal("/wave/v1/waves/get-batch", connection.Url);
        Assert.Equal(
            """{"waves":[{"waveId":{"seeds":["genre:rock"]}},{"waveId":{"seeds":["genre:unknown"]}}]}""",
            connection.Body);
        Assert.Equal("not found", Assert.Single(result!.Errors!).Error);
    }

    [Fact]
    public async Task WaveShareAndAssets_BuildTheExpectedRequests()
    {
        var connection = new RecordingConnection();
        var wave = new WaveClient(connection);

        connection.NextResult = new WaveShareLink { ShareId = "share-1" };
        var link = await wave.CreateWaveShareAsync("artist:12345");
        Assert.Equal(HttpMethod.Put, connection.Method);
        Assert.Equal("/wave/v1/shares", connection.Url);
        Assert.Equal("""{"seeds":["artist:12345"]}""", connection.Body);
        Assert.Equal("share-1", link!.ShareId);

        await wave.CreateWaveShareAsync(["genre:rock", "settingDiversity:discover"]);
        Assert.Equal("""{"seeds":["genre:rock","settingDiversity:discover"]}""", connection.Body);

        connection.NextResult = new WaveShare { Data = new SimilarEntityData() };
        _ = await wave.GetWaveShareAsync("s 1");
        Assert.Equal(HttpMethod.Get, connection.Method);
        Assert.Equal("/wave/v1/shares/s%201", connection.Url);

        connection.NextResult = new WaveAnimations { CollectionAnimation = "u1" };
        var animations = await wave.GetWaveAnimationsAsync();
        Assert.Equal("/custom-wave/animations", connection.Url);
        Assert.Equal("u1", animations!.CollectionAnimation);

        connection.NextResult = new WaveButton { Title = "Start", Seeds = ["user:onyourwave"] };
        var button = await wave.GetWaveButtonAsync();
        Assert.Equal("/custom-wave/wave-button/personal-collection", connection.Url);
        Assert.Equal("Start", button!.Title);
    }

    [Fact]
    public void Deserializes_WaveButtonAndRooms()
    {
        const string buttonJson =
            """
            { "result": { "title": "Wave", "header": "H", "animationUrl": "a", "backgroundImageUrl": "b",
              "stationId": "s", "seeds": ["user:onyourwave"], "colors": { "average": "#000", "waveText": "#fff" },
              "agent": { "animationUri": "an" } } }
            """;
        var button = JsonSerializer.Deserialize(buttonJson, YandexMusicJson.TypeInfo<ApiResponse<WaveButton>>())!.Result!;

        Assert.Equal("Wave", button.Title);
        Assert.Equal("s", button.StationId);
        Assert.Equal("#fff", button.Colors!.WaveText);
        Assert.Equal("an", button.Agent!.AnimationUri);

        const string roomJson =
            """
            { "result": { "id": "r1", "name": "Evening", "owner": { "uid": 5, "name": "U", "status": "active" },
              "members": [ { "uid": 5, "name": "U" } ], "wave": { "name": "W" }, "status": "open", "timestamp": "ts" } }
            """;
        var room = JsonSerializer.Deserialize(roomJson, YandexMusicJson.TypeInfo<ApiResponse<WaveRoom>>())!.Result!;

        Assert.Equal("Evening", room.Name);
        Assert.Equal(5L, room.Owner!.Uid);
        Assert.Equal("active", room.Owner.Status);
        Assert.Single(room.Members!);
        Assert.Equal("W", room.Wave!.Name);
        Assert.Equal("ts", room.Timestamp);
    }

    [Fact]
    public async Task RadioRegions_BuildTheExpectedRequests()
    {
        var connection = new RecordingConnection { NextResult = new RadioRegions { Regions = [new RadioRegion { Slug = "moscow", Name = "Moscow", IsPinned = true }] } };
        var regions = new RadioRegionsClient(connection);

        var all = await regions.GetRegionsAsync();
        Assert.Equal("/radio/v1/regions/landing", connection.Url);
        Assert.Equal("moscow", Assert.Single(all!.Regions!).Slug);
        Assert.True(all.Regions![0].IsPinned);

        connection.NextResult = new RadioRegion { Slug = "spb", Name = "Saint Petersburg" };
        var region = await regions.GetRegionAsync("s pb");
        Assert.Equal("/radio/v1/regions/s%20pb", connection.Url);
        Assert.Equal("spb", region!.Slug);

        connection.NextResult = new RadioUserRegion { Region = new RadioRegion { Slug = "moscow" } };
        var user = await regions.GetUserRegionAsync();
        Assert.Equal("/radio/v1/user/region", connection.Url);
        Assert.Equal("moscow", user!.Region!.Slug);
    }

    [Fact]
    public async Task WaveRooms_BuildTheExpectedRequests()
    {
        var connection = new RecordingConnection
        {
            NextResult = new List<WaveRoom> { new() { Id = "r1", Name = "Room" } },
        };
        var rooms = new WaveRoomsClient(connection);

        var list = await rooms.GetRoomsAsync();
        Assert.Equal(HttpMethod.Get, connection.Method);
        Assert.Equal("/wave/rooms", connection.Url);
        Assert.Equal("Room", Assert.Single(list).Name);

        connection.NextResult = new WaveRoom { Id = "r2", Name = "Created" };
        var created = await rooms.CreateRoomAsync();
        Assert.Equal(HttpMethod.Post, connection.Method);
        Assert.Equal("/wave/rooms", connection.Url);
        Assert.Null(connection.Body);
        Assert.Equal("Created", created!.Name);

        await rooms.GetRoomAsync("r 2");
        Assert.Equal(HttpMethod.Get, connection.Method);
        Assert.Equal("/wave/rooms/r%202", connection.Url);

        await rooms.RenameRoomAsync("r2", "New name");
        Assert.Equal(HttpMethod.Put, connection.Method);
        Assert.Equal("/wave/rooms/r2", connection.Url);
        Assert.Equal("""{"name":"New name"}""", connection.Body);

        await rooms.EnterRoomAsync("r2");
        Assert.Equal(HttpMethod.Put, connection.Method);
        Assert.Equal("/wave/rooms/r2/enter", connection.Url);
        Assert.Null(connection.Body);

        connection.NextResult = EmptyObject;
        Assert.True(await rooms.ExitRoomAsync("r2"));
        Assert.Equal(HttpMethod.Put, connection.Method);
        Assert.Equal("/wave/rooms/r2/exit", connection.Url);
        Assert.Null(connection.Body);

        connection.NextResult = new WaveRoomReference { RoomId = "r3" };
        var reference = await rooms.ResolveRoomAsync(["a", "b"]);
        Assert.Equal(HttpMethod.Put, connection.Method);
        Assert.Equal("/wave/rooms/resolve", connection.Url);
        Assert.Equal("""{"seeds":["a","b"]}""", connection.Body);
        Assert.Equal("r3", reference!.RoomId);

        await rooms.ResolveRoomAsync("artist:1");
        Assert.Equal("""{"seeds":["artist:1"]}""", connection.Body);
    }

    private static JsonElement CreateEmptyObject()
    {
        using var document = JsonDocument.Parse("{}");
        return document.RootElement.Clone();
    }
}
