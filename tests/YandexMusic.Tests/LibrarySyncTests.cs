using System.Text.Json;
using YandexMusic.Endpoints;
using YandexMusic.Http;
using YandexMusic.Models.Library;
using YandexMusic.Serialization;
using YandexMusic.Tests.Infrastructure;
using Xunit;

namespace YandexMusic.Tests;

/// <summary>Verifies the collection id, collection sync, liked pages and disliked clip endpoints.</summary>
public sealed class LibrarySyncTests
{
    [Fact]
    public async Task AllIds_UsesTheLibraryPath()
    {
        var connection = new RecordingConnection();

        await new LibraryClient(connection).GetAllIdsAsync();

        Assert.Equal(HttpMethod.Get, connection.Method);
        Assert.Equal("/library/all-ids", connection.Url);
    }

    [Fact]
    public async Task CollectionSync_SendsRevisionsAndPlaylists()
    {
        var connection = new RecordingConnection();
        var revisions = new Dictionary<CollectionSyncType, int?>
        {
            [CollectionSyncType.LikedTracks] = 5,
            [CollectionSyncType.LikedAlbums] = null,
        };

        await new LibraryClient(connection).CollectionSyncAsync(
            revisions,
            likedPlaylists: [new CollectionSyncPlaylistRevision { Uid = "1", Kind = "2", Revision = 3 }]);

        Assert.Equal(HttpMethod.Post, connection.Method);
        Assert.Equal("/collection/sync", connection.Url);
        using var body = JsonDocument.Parse(connection.Body!);
        var root = body.RootElement;
        Assert.Equal(5, root.GetProperty("likedTracks").GetProperty("revision").GetInt32());
        Assert.True(root.GetProperty("likedAlbums").GetProperty("allValuesRequired").GetBoolean());
        var liked = root.GetProperty("likedPlaylists").GetProperty("playlists")[0];
        Assert.Equal("1", liked.GetProperty("uid").GetString());
        Assert.Equal("2", liked.GetProperty("kind").GetString());
        Assert.Equal(3, liked.GetProperty("revision").GetInt32());
        Assert.False(liked.TryGetProperty("snapshot", out _));
        Assert.False(root.TryGetProperty("ownPlaylists", out _));
    }

    [Fact]
    public async Task CollectionSync_PlaylistAllValuesRequiredAndOwnPlaylists()
    {
        var connection = new RecordingConnection();
        await new LibraryClient(connection).CollectionSyncAsync(
            new Dictionary<CollectionSyncType, int?> { [CollectionSyncType.PresavedAlbums] = null },
            ownPlaylists: [new CollectionSyncPlaylistRevision { Uid = "1", Kind = "9", AllValuesRequired = true }]);

        using var body = JsonDocument.Parse(connection.Body!);
        Assert.True(body.RootElement.GetProperty("presavedAlbums").GetProperty("allValuesRequired").GetBoolean());
        Assert.True(body.RootElement.GetProperty("ownPlaylists").GetProperty("playlists")[0].GetProperty("allValuesRequired").GetBoolean());
    }

    [Fact]
    public async Task LikedAlbumsPage_BuildsQueryWithOptionalSorting()
    {
        var connection = new RecordingConnection();
        await new LibraryClient(connection).GetLikedAlbumsPageAsync("user", 1, 50, "year", "desc", "podcast");

        Assert.Equal(
            "/users/user/likes/albums/page?rich=true&page=1&pageSize=50&sort-by=year&sort-order=desc&metaType=podcast",
            connection.Url);
    }

    [Fact]
    public async Task LikedArtistsPage_BuildsQueryWithTimestamps()
    {
        var connection = new RecordingConnection();
        await new LibraryClient(connection).GetLikedArtistsPageAsync("user");

        Assert.Equal("/users/user/likes/artists/page?withTimestamps=true&page=0&pageSize=100", connection.Url);
    }

    [Fact]
    public async Task DislikedClips_PostJsonAndReturnTrue()
    {
        var connection = new RecordingConnection();
        var result = await new LibraryClient(connection).AddDislikedClipsAsync("user", ["c1", "c2"]);

        Assert.True(result);
        Assert.Equal(HttpMethod.Post, connection.Method);
        Assert.Equal("/users/user/dislikes/clips/actions/add", connection.Url);
        using var body = JsonDocument.Parse(connection.Body!);
        var clips = body.RootElement.GetProperty("clips");
        Assert.Equal("c1", clips[0].GetProperty("clipId").GetString());
        Assert.Equal("c2", clips[1].GetProperty("clipId").GetString());
    }

    [Fact]
    public void Models_Deserialize()
    {
        const string idsJson =
            """
            { "result": { "defaultLibrary": { "a": 1 }, "albums": { "b": 2 } } }
            """;
        var ids = JsonSerializer.Deserialize(idsJson, YandexMusicJson.TypeInfo<ApiResponse<LibraryIds>>())!.Result!;
        Assert.Equal(1L, ids.DefaultLibrary!["a"]);
        Assert.Equal(2L, ids.Albums!["b"]);
        Assert.Null(ids.Playlists);

        const string syncJson =
            """
            { "result": { "values": {
              "likedTracks": { "info": { "revision": 4, "snapshot": 2, "checksum": {} },
                "values": { "liked": [ { "trackId": "1", "albumId": 2, "timestamp": "t" } ] } },
              "ownPlaylists": { "values": { "playlists": [ { "compositeData": { "uid": 1, "kind": 2 },
                "info": { "revision": 7 }, "values": [ { "trackId": "9" } ] } ] } }
            } } }
            """;
        var sync = JsonSerializer.Deserialize(syncJson, YandexMusicJson.TypeInfo<ApiResponse<CollectionSync>>())!.Result!;
        Assert.Equal(4, sync.Values!.LikedTracks!.Info!.Revision);
        Assert.Equal("1", sync.Values.LikedTracks.Values!.Liked![0].TrackId);
        Assert.Equal("2", sync.Values.LikedTracks.Values.Liked[0].AlbumId);
        var playlist = sync.Values.OwnPlaylists!.Values!.Playlists![0];
        Assert.Equal("1", playlist.CompositeData!.Uid);
        Assert.Equal("9", playlist.Values![0].TrackId);

        const string pageJson =
            """
            { "result": { "albums": [ { "type": "album", "id": "5", "album": { "id": "5", "title": "A" } } ],
              "pager": { "total": 5, "page": 0, "perPage": 100 } } }
            """;
        var page = JsonSerializer.Deserialize(pageJson, YandexMusicJson.TypeInfo<ApiResponse<LikedAlbumsPage>>())!.Result!;
        Assert.Equal("A", page.Albums![0].Album!.Title);
        Assert.Equal(5, page.Pager!.Total);
    }
}
