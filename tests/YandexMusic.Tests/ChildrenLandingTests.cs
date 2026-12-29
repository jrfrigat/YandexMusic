using System.Text.Json;
using YandexMusic.Endpoints;
using YandexMusic.Http;
using YandexMusic.Models;
using YandexMusic.Models.Catalogue;
using YandexMusic.Models.Landing;
using YandexMusic.Serialization;
using YandexMusic.Tests.Infrastructure;
using Xunit;

namespace YandexMusic.Tests;

/// <summary>
/// Verifies the children's section endpoints: their exact URLs and query parameters, and the
/// deserialization of the landing items with string and object covers.
/// </summary>
public sealed class ChildrenLandingTests
{
    [Fact]
    public async Task CatalogueAndEditorialEndpoints_BuildPaths()
    {
        var connection = new RecordingConnection();
        var client = new ChildrenLandingClient(connection);

        await client.GetCatalogueAsync();
        Assert.Equal("/children-landing/catalogue", connection.Url);
        Assert.Equal(HttpMethod.Get, connection.Method);

        await client.GetCategoryAsync("fairytales");
        Assert.Equal("/children-landing/category/fairytales", connection.Url);

        await client.GetCategoryAlbumsAsync("songs");
        Assert.Equal("/children-landing/category/songs/albums", connection.Url);

        await client.GetEditorialAlbumsAsync("best");
        Assert.Equal("/children-landing/editorial/album/best", connection.Url);

        await client.GetEditorialPlaylistsAsync("best");
        Assert.Equal("/children-landing/editorial/playlist/best", connection.Url);

        await client.GetCompilationAsync("comp");
        Assert.Equal("/children-landing/compilations/comp", connection.Url);
    }

    [Fact]
    public async Task KidsLikedEndpoints_SendPagingQuery()
    {
        var connection = new RecordingConnection();
        var client = new ChildrenLandingClient(connection);

        await client.GetLikedAlbumsAsync(page: 1, pageSize: 50);
        Assert.Equal("/landing-blocks/collection/kids/albums-liked?page=1&pageSize=50", connection.Url);

        await client.GetLikedPlaylistsAsync();
        Assert.Equal("/landing-blocks/collection/kids/playlists-liked?page=0&pageSize=20", connection.Url);

        await client.GetLikedTracksAsync(page: 3, pageSize: 5);
        Assert.Equal("/landing-blocks/collection/kids/tracks-liked?page=3&pageSize=5", connection.Url);
    }

    [Fact]
    public void Deserializes_LandingItemsWithStringAndObjectCovers()
    {
        const string json =
            """
            { "result": {
              "title": "Kids",
              "items": [ {
                "type": "album",
                "title": "Item",
                "imageUrl": "https://example.test/image.png",
                "likeTimestamp": "2024-01-01T00:00:00Z",
                "style": { "titleColor": "#000000" },
                "data": {
                  "id": "1", "title": "Data", "album": { "id": 2, "title": "Album" },
                  "covers": [ "avatars/cover1", { "uri": "avatars/cover2", "type": "pic" } ],
                  "viewAllAction": { "deeplink": "app://all" },
                  "style": { "backgroundColor": "#ffffff" },
                  "millisecondsUntilRelease": 60000
                }
              } ],
              "pager": { "total": 1, "page": 0, "perPage": 20 },
              "web": { "meta": { "title": "Kids", "description": "Desc" } }
            } }
            """;

        var items = JsonSerializer.Deserialize(json, YandexMusicJson.TypeInfo<ApiResponse<LandingItems>>())!.Result!;

        Assert.Equal("Kids", items.Title);
        var item = Assert.Single(items.Items!);
        Assert.Equal("Item", item.Title);
        Assert.Equal("#000000", item.Style!.TitleColor);
        Assert.Equal("Album", item.Data!.Album!.Title);
        Assert.Equal("#ffffff", item.Data.Style!.BackgroundColor);
        Assert.Equal("app://all", item.Data.ViewAllAction!.Deeplink);
        Assert.Equal(60000, item.Data.MillisecondsUntilRelease);
        Assert.Equal(2, item.Data.Covers!.Count);
        Assert.Equal("avatars/cover1", item.Data.Covers[0].Uri);
        Assert.Equal(CoverType.Pic, item.Data.Covers[1].Type);
        Assert.Equal(20, items.Pager!.PerPage);
        Assert.Equal("Desc", items.Web!.Meta!.Description);
    }

    [Fact]
    public void Deserializes_ChildrenCatalogueModels()
    {
        const string catalogueJson =
            """
            { "result": { "title": "Kids", "blocks": [ { "id": "b1", "type": "category", "entities": [ { "id": "e1", "type": "category", "data": { "categoryId": "songs", "title": "Songs" } } ] } ] } }
            """;
        const string albumsJson =
            """
            { "result": { "title": "Albums", "typeForFrom": "kids", "albums": [ 1, 2, 3 ] } }
            """;

        var catalogue = JsonSerializer.Deserialize(catalogueJson, YandexMusicJson.TypeInfo<ApiResponse<Catalogue>>())!.Result!;
        var albums = JsonSerializer.Deserialize(albumsJson, YandexMusicJson.TypeInfo<ApiResponse<CategoryAlbums>>())!.Result!;

        Assert.Equal("Songs", catalogue.Blocks![0].Entities![0].Data!.Value.GetProperty("title").GetString());
        Assert.Equal([1L, 2L, 3L], albums.Albums);
    }
}
