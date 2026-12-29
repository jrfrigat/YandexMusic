using YandexMusic.Endpoints;
using YandexMusic.Models;
using YandexMusic.Models.Albums;
using YandexMusic.Models.Playlists;
using YandexMusic.Models.Tracks;
using YandexMusic.Tests.Infrastructure;
using Xunit;

namespace YandexMusic.Tests;

/// <summary>Verifies the playlist cover, position and typed diff additions.</summary>
public sealed class PlaylistsCoverAndDiffTests
{
    [Fact]
    public async Task UploadCover_SendsMultipartImageWithAuthorization()
    {
        var connection = new RecordingConnection { NextResult = new Playlist { Title = "Covered" } };
        await using var image = new MemoryStream([1, 2, 3]);

        var playlist = await new PlaylistsClient(connection).UploadCoverAsync("user", "5", image, "cover.png");

        Assert.Equal("Covered", playlist!.Title);
        Assert.Equal(HttpMethod.Post, connection.Method);
        Assert.Equal("/users/user/playlists/5/cover/upload", connection.Url);
        Assert.Equal("image", connection.UploadField);
        Assert.Equal("cover.png", connection.UploadFileName);
        Assert.True(connection.UploadWithAuthorization);
        Assert.Equal(new byte[] { 1, 2, 3 }, connection.UploadContent);
    }

    [Fact]
    public async Task ClearCover_PostsToCoverClear()
    {
        var connection = new RecordingConnection { NextResult = new Playlist() };

        await new PlaylistsClient(connection).ClearCoverAsync("user", "5");

        Assert.Equal(HttpMethod.Post, connection.Method);
        Assert.Equal("/users/user/playlists/5/cover/clear", connection.Url);
        Assert.Null(connection.Body);
    }

    [Fact]
    public async Task ChangePosition_SendsFromAndToInQuery()
    {
        var connection = new RecordingConnection { NextResult = "ok" };
        var client = new PlaylistsClient(connection);

        Assert.True(await client.ChangePositionAsync("user", "5", 1, 3));
        Assert.Equal(HttpMethod.Post, connection.Method);
        Assert.Equal("/users/user/playlists/5/change-position?from=1&to=3", connection.Url);

        connection.NextResult = "no";
        Assert.False(await client.ChangePositionAsync("user", "5", 1, 3));
    }

    [Fact]
    public void DiffBuilder_MergesInsertsAtTheSamePositionAndUsesAlbumIdKey()
    {
        var json = new PlaylistDiffBuilder()
            .AddInsert(1, "10:20")
            .AddInsert(1, "11:21")
            .AddDelete(3, 4)
            .AddInsert(5, new TrackId { TrackNumber = "0", Id = "12", AlbumId = "22" })
            .ToJson();

        Assert.Equal(
            """[{"op":"insert","at":1,"tracks":[{"id":"10","albumId":"20"},{"id":"11","albumId":"21"}]},{"op":"delete","from":3,"to":4},{"op":"insert","at":5,"tracks":[{"id":"12","albumId":"22"}]}]""",
            json);
    }

    [Fact]
    public void DiffBuilder_ResolvesTrackShortAlbumFromEmbeddedTrack()
    {
        var shortTrack = new TrackShort
        {
            Id = "7",
            Track = new Track { Albums = [new Album { Id = "8" }] },
        };

        var json = new PlaylistDiffBuilder().AddInsert(0, shortTrack).ToJson();

        Assert.Equal("""[{"op":"insert","at":0,"tracks":[{"id":"7","albumId":"8"}]}]""", json);
    }

    [Theory]
    [InlineData("")]
    [InlineData("123")]
    [InlineData(":7")]
    [InlineData("7:")]
    public void DiffBuilder_RejectsMalformedTrackReferences(string value)
        => Assert.Throws<ArgumentException>(() => new PlaylistDiffBuilder().AddInsert(0, value));

    [Fact]
    public void DiffBuilder_RejectsTrackIdWithoutAlbum()
        => Assert.Throws<ArgumentException>(() => new PlaylistDiffBuilder().AddInsert(0, new TrackId { Id = "1" }));

    [Fact]
    public async Task InsertTracks_PostsMergedDiffToChange()
    {
        var connection = new RecordingConnection { NextResult = new Playlist() };

        await new PlaylistsClient(connection).InsertTracksAsync("user", "5", ["1:2", "3:4"], at: 5, revision: 7);

        Assert.Equal(HttpMethod.Post, connection.Method);
        Assert.Equal("/users/user/playlists/5/change", connection.Url);
        var decoded = Uri.UnescapeDataString(connection.Body!.Replace('+', ' '));
        Assert.Contains("kind=5", decoded);
        Assert.Contains("revision=7", decoded);
        Assert.Contains("""[{"op":"insert","at":5,"tracks":[{"id":"1","albumId":"2"},{"id":"3","albumId":"4"}]}]""", decoded);
    }

    [Fact]
    public async Task ChangeBuilder_PostsBuilderDiff()
    {
        var connection = new RecordingConnection();
        var builder = new PlaylistDiffBuilder().AddDelete(0, 1);

        await new PlaylistsClient(connection).ChangeAsync("user", "5", builder, revision: 2);

        var decoded = Uri.UnescapeDataString(connection.Body!.Replace('+', ' '));
        Assert.Contains("""[{"op":"delete","from":0,"to":1}]""", decoded);
    }
}
