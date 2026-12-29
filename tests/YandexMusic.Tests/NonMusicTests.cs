using System.Text.Json;
using YandexMusic.Endpoints;
using YandexMusic.Http;
using YandexMusic.Models.Catalogue;
using YandexMusic.Serialization;
using YandexMusic.Tests.Infrastructure;
using Xunit;

namespace YandexMusic.Tests;

/// <summary>
/// Verifies the non-music (books and podcasts) endpoints: their exact URLs and query parameters, and
/// the deserialization of the catalogue and chart models.
/// </summary>
public sealed class NonMusicTests
{
    [Fact]
    public async Task CatalogueAndCategoryEndpoints_BuildPaths()
    {
        var connection = new RecordingConnection();
        var client = new NonMusicClient(connection);

        await client.GetCatalogueAsync();
        Assert.Equal("/non-music/catalogue", connection.Url);
        Assert.Equal(HttpMethod.Get, connection.Method);

        await client.GetCategoryAsync("PODCASTS MENU");
        Assert.Equal("/non-music/category/PODCASTS%20MENU", connection.Url);

        await client.GetCategoryAlbumsAsync("cats");
        Assert.Equal("/non-music/category/cats/albums", connection.Url);

        await client.GetEditorialAlbumsAsync("best");
        Assert.Equal("/non-music/editorial/album/best", connection.Url);

        await client.GetEditorialPlaylistsAsync("best");
        Assert.Equal("/non-music/editorial/playlist/best", connection.Url);

        await client.GetCompilationAsync("comp 1");
        Assert.Equal("/non-music/compilations/comp%201", connection.Url);
    }

    [Fact]
    public async Task BookshelfAndChartEndpoints_SendPagingAndTypeQuery()
    {
        var connection = new RecordingConnection();
        var client = new NonMusicClient(connection);

        await client.GetLikedAsync(page: 2, pageSize: 10);
        Assert.Equal("/non-music/bookshelf/liked?page=2&pageSize=10", connection.Url);

        await client.GetRecentlyPlayedAsync();
        Assert.Equal("/non-music/bookshelf/recently-played?page=0&pageSize=20", connection.Url);

        await client.GetBookshelfAsync();
        Assert.Equal("/non-music/bookshelf", connection.Url);

        await client.GetNewEpisodesAsync();
        Assert.Equal("/non-music/new-episodes", connection.Url);

        await client.GetContinueListenAsync();
        Assert.Equal("/landing-blocks/non-music/continue-listen?type=ALL", connection.Url);

        await client.GetContinueListenAsync("AUDIOBOOK");
        Assert.Equal("/landing-blocks/non-music/continue-listen?type=AUDIOBOOK", connection.Url);

        await client.GetPodcastsChartAsync();
        Assert.Equal("/chart/podcasts", connection.Url);

        await client.GetPodcastsChartCategoryAsync("comedy");
        Assert.Equal("/chart/podcasts/category/comedy", connection.Url);

        await client.GetAlbumsChartAsync();
        Assert.Equal("/chart/albums", connection.Url);
    }

    [Fact]
    public async Task AboutEndpoints_BuildPaths()
    {
        var connection = new RecordingConnection();
        var client = new NonMusicClient(connection);

        await client.GetBookAboutAsync("10");
        Assert.Equal("/non-music/blocks/books/10/about", connection.Url);

        await client.GetPodcastAboutAsync("20");
        Assert.Equal("/non-music/blocks/podcasts/20/about", connection.Url);

        await client.GetEpisodeAboutAsync("30");
        Assert.Equal("/non-music/blocks/podcasts/episodes/30/about", connection.Url);
    }

    [Fact]
    public void Deserializes_CatalogueWithNestedEntities()
    {
        const string json =
            """
            { "result": {
              "title": "Books",
              "rupEnabled": true,
              "blocks": [ {
                "id": "b1", "title": "Categories", "type": "menu", "typeForFrom": "cat",
                "viewAllUrl": "https://example.test/all", "viewAllUrlScheme": "deep",
                "entities": [
                  { "id": "e1", "type": "album", "data": { "id": 7, "title": "Dune" } },
                  { "id": "e2", "type": "category", "data": { "categoryId": "cats", "title": "Cats" } }
                ]
              } ]
            } }
            """;

        var catalogue = JsonSerializer.Deserialize(json, YandexMusicJson.TypeInfo<ApiResponse<Catalogue>>())!.Result!;

        Assert.Equal("Books", catalogue.Title);
        Assert.True(catalogue.RupEnabled);
        var block = Assert.Single(catalogue.Blocks!);
        Assert.Equal("Categories", block.Title);
        Assert.Equal("deep", block.ViewAllUrlScheme);
        Assert.Equal(2, block.Entities!.Count);
        Assert.Equal("album", block.Entities[0].Type);
        Assert.Equal(7, block.Entities[0].Data!.Value.GetProperty("id").GetInt32());
        Assert.Equal("cats", block.Entities[1].Data!.Value.GetProperty("categoryId").GetString());
    }

    [Fact]
    public void Deserializes_BookshelfAndChart()
    {
        const string bookshelfJson =
            """
            { "result": {
              "title": "Shelf", "typeForFrom": "shelf",
              "entities": [ { "type": "album", "album": { "id": 1, "title": "Book" }, "listeningDate": "2024-01-01" } ],
              "pager": { "total": 1, "page": 0, "perPage": 20 }
            } }
            """;
        const string chartJson =
            """
            { "result": {
              "chartType": "albums", "title": "Chart", "backgroundVideoId": "v1",
              "chartPositions": [ {
                "album": { "id": "5", "title": "Album" },
                "chartPosition": { "position": 3, "progress": "up", "shift": 2 },
                "blockEntityDataId": "d1"
              } ]
            } }
            """;

        var bookshelf = JsonSerializer.Deserialize(bookshelfJson, YandexMusicJson.TypeInfo<ApiResponse<Bookshelf>>())!.Result!;
        var chart = JsonSerializer.Deserialize(chartJson, YandexMusicJson.TypeInfo<ApiResponse<AlbumChart>>())!.Result!;

        Assert.Equal("Book", bookshelf.Entities![0].Album!.Title);
        Assert.Equal(20, bookshelf.Pager!.PerPage);
        Assert.Equal("v1", chart.BackgroundVideoId);
        var item = Assert.Single(chart.ChartPositions!);
        Assert.Equal("Album", item.Album!.Title);
        Assert.Equal("up", item.ChartPosition!.Progress);
        Assert.Equal(2, item.ChartPosition.Shift);
    }

    [Fact]
    public void Deserializes_AboutAndContinueListenModels()
    {
        const string aboutJson =
            """
            { "result": {
              "title": "Book", "description": "Desc", "likesCount": 5, "contentWarning": "16+",
              "contentRestrictions": { "available": true, "disclaimers": ["x"] },
              "artists": [ { "name": "Author" } ]
            } }
            """;
        const string continueJson =
            """
            { "result": {
              "bookshelf": { "title": "Books", "bookCount": 2, "covers": [ { "uri": "avatars/a" } ] },
              "lastPlayed": { "type": "track", "data": { "track": { "id": 9, "title": "Episode" }, "durationLeft": 30 } }
            } }
            """;

        var about = JsonSerializer.Deserialize(aboutJson, YandexMusicJson.TypeInfo<ApiResponse<NonMusicAbout>>())!.Result!;
        var listen = JsonSerializer.Deserialize(continueJson, YandexMusicJson.TypeInfo<ApiResponse<ContinueListen>>())!.Result!;

        Assert.Equal("Author", about.Artists![0].Name);
        Assert.True(about.ContentRestrictions!.Available);
        Assert.Equal(2, listen.Bookshelf!.BookCount);
        Assert.Equal("avatars/a", listen.Bookshelf.Covers![0].Uri);
        Assert.Equal("Episode", listen.LastPlayed!.Data!.Track!.Title);
        Assert.Equal(30, listen.LastPlayed.Data.DurationLeft);
    }

    [Fact]
    public void Deserializes_NewEpisodesAndEditorialPlaylists()
    {
        const string episodesJson =
            """
            { "result": {
              "title": "New", "blocks": [ { "id": "n1", "title": "Today", "type": "episodes",
                "entities": [ { "type": "track", "track": { "id": "1", "title": "Ep" } } ] } ]
            } }
            """;
        const string editorialJson =
            """
            { "result": { "title": "Best", "typeForFrom": "best", "entities": [ { "uid": 10, "kind": 20 } ] } }
            """;

        var episodes = JsonSerializer.Deserialize(episodesJson, YandexMusicJson.TypeInfo<ApiResponse<NewEpisodes>>())!.Result!;
        var editorial = JsonSerializer.Deserialize(editorialJson, YandexMusicJson.TypeInfo<ApiResponse<EditorialPlaylists>>())!.Result!;

        Assert.Equal("Ep", episodes.Blocks![0].Entities![0].Track!.Title);
        Assert.Equal(10, editorial.Entities![0].Uid);
        Assert.Equal(20, editorial.Entities[0].Kind);
    }
}
