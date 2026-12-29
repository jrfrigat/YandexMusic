using System.Text.Json;
using YandexMusic.Endpoints;
using YandexMusic.Http;
using YandexMusic.Models;
using YandexMusic.Models.Landing;
using YandexMusic.Serialization;
using YandexMusic.Tests.Infrastructure;
using Xunit;

namespace YandexMusic.Tests;

/// <summary>
/// Verifies the request shapes and response models of the extended landing endpoints: block
/// entities, skeletons and their typed content, the infinite feed, wizard, top charts and tags.
/// </summary>
public sealed class LandingExtrasTests
{
    [Fact]
    public async Task GetBlockEntities_BuildsPaginatedUrl()
    {
        var connection = new RecordingConnection();
        await new LandingClient(connection).GetBlockEntitiesAsync("block-1", 2, 10);

        Assert.Equal(HttpMethod.Get, connection.Method);
        Assert.Equal("/landing/block/block-1/entities?page=2&pageSize=10", connection.Url);
    }

    [Fact]
    public async Task GetSkeleton_SendsExplicitQueryValues()
    {
        var connection = new RecordingConnection();
        var client = new LandingClient(connection);

        await client.GetSkeletonAsync("web_main", showWizard: true, locations: "moscow");
        Assert.Equal("/landing/skeleton/web_main?showWizard=true&locations=moscow", connection.Url);

        await client.GetSkeletonAsync();
        Assert.Equal("/landing/skeleton/main", connection.Url);
    }

    [Fact]
    public async Task GetSkeletonBlock_EmptyItemsResolveAsLandingItems()
    {
        var connection = new RecordingConnection { NextResult = Parse("""{ "items": [] }""") };

        var content = await new LandingClient(connection).GetSkeletonBlockAsync(
            new SkeletonSource { Uri = "/landing-blocks/empty" },
            count: 5);

        Assert.Equal("/landing-blocks/empty?count=5", connection.Url);
        Assert.NotNull(content);
        Assert.Equal("landing-items", content!.Kind);
        Assert.NotNull(content.As<LandingItems>());
    }

    [Fact]
    public async Task GetSkeletonBlock_RecognizesNewReleasesAndFallsBackToUnknown()
    {
        var connection = new RecordingConnection
        {
            NextResult = Parse("""{ "newReleases": [ { "album": { "id": "1", "title": "A" } } ] }"""),
        };
        var client = new LandingClient(connection);

        var releases = await client.GetSkeletonBlockAsync("/landing-blocks/new-releases");
        Assert.Equal("skeleton-new-releases", releases!.Kind);
        Assert.Equal("A", Assert.Single(releases.As<SkeletonNewReleases>()!.NewReleases!).Album!.Title);

        connection.NextResult = Parse("""{ "somethingElse": true }""");
        var unknown = await client.GetSkeletonBlockAsync("/landing-blocks/mystery");
        Assert.Null(unknown!.Kind);
        var fallback = Assert.IsType<SkeletonUnknownBlock>(unknown.Content);
        Assert.True(fallback.Data!.Value.GetProperty("somethingElse").GetBoolean());
    }

    [Theory]
    [InlineData("https://example.org/block")]
    [InlineData("//example.org/block")]
    [InlineData("landing-blocks/relative")]
    public async Task GetSkeletonBlock_RejectsNonRelativeSource(string uri)
    {
        var connection = new RecordingConnection();
        await Assert.ThrowsAsync<ArgumentException>(() => new LandingClient(connection).GetSkeletonBlockAsync(uri));
    }

    [Fact]
    public async Task GetSpecialHeader_EmptyObjectBecomesNull()
    {
        var connection = new RecordingConnection { NextResult = new SpecialHeader() };

        var header = await new LandingClient(connection).GetSpecialHeaderAsync();

        Assert.Null(header);
        Assert.Equal("/landing/special-header", connection.Url);
    }

    [Fact]
    public async Task GetInfiniteFeed_BuildsQueryWithOptionalLandingType()
    {
        var connection = new RecordingConnection();
        var client = new LandingClient(connection);

        await client.GetInfiniteFeedAsync(3, "kids", "generic");
        Assert.Equal("/infinite-feed?batchNumber=3&supportedBlocks=generic&landingType=kids", connection.Url);

        await client.GetInfiniteFeedAsync();
        Assert.Equal("/infinite-feed?batchNumber=0&supportedBlocks=generic", connection.Url);
    }

    [Fact]
    public async Task GetTopByGenre_BuildsQueryWithOptionalParameters()
    {
        var connection = new RecordingConnection();
        await new LandingClient(connection).GetTopByGenreAsync(
            "artists", "rock", "month", page: 1, pageSize: 30, popularTracksPerArtist: 5, chartRegion: "russia");

        Assert.Equal(
            "/top/artists?genre=rock&period=month&page=1&pageSize=30&popularTracksPerArtist=5&chartRegion=russia",
            connection.Url);
    }

    [Fact]
    public async Task WizardEndpoints_BuildJsonBodiesAndQueryStrings()
    {
        var connection = new RecordingConnection();
        var client = new LandingClient(connection);

        await client.GetFeedWizardArtistsAsync("rock", 10, showedArtists: ["1"], unlikedArtists: ["3"]);
        Assert.Equal(HttpMethod.Post, connection.Method);
        Assert.Equal("/feed/wizard2-new/get-artists-by-genre", connection.Url);
        Assert.Equal(
            """{"genre":"rock","countOfNewArtists":10,"showedArtists":["1"],"likedArtists":[],"unlikedArtists":["3"]}""",
            connection.Body);

        await client.FinishFeedWizardAsync("rock", likedArtists: ["1", "2"]);
        Assert.Equal("/feed/wizard2-new/finish", connection.Url);
        Assert.Equal("""{"genre":"rock","likedArtists":["1","2"],"unlikedArtists":[]}""", connection.Body);

        await client.GetFeedWizardEntryBlockAsync(["10", "20"]);
        Assert.Equal(HttpMethod.Get, connection.Method);
        Assert.Equal("/feed/wizard/entry-block?artist-ids=10,20", connection.Url);
    }

    [Fact]
    public async Task FeedPromotionAndSeenAndTagBlock_BuildExpectedRequests()
    {
        var connection = new RecordingConnection();
        var client = new LandingClient(connection);

        await client.GetFeedPromotionAsync("p1", checkContent: true);
        Assert.Equal("/feed/promotions/p1?checkContent=true", connection.Url);

        await client.MarkFeedPlaylistSeenAsync("100:1");
        Assert.Equal("/feed/playlists/seen?playlistId=100%3A1", connection.Url);

        await client.GetTagBlockEntitiesAsync("rock", "meta_tag_new_albums", 1, 40);
        Assert.Equal(
            "/landing-blocks/entities/tag/rock/block/meta_tag_new_albums?page=1&page-size=40",
            connection.Url);

        await client.GetPromoPreviewAsync("p2");
        Assert.Equal("/landing/promo/preview?promoId=p2", connection.Url);

        await client.GetPersonalTopArtistsAsync();
        Assert.Equal("/personal/top/artists/month", connection.Url);
    }

    [Fact]
    public async Task GetLanding_DoesNotPassAnotherUsersIdentifier()
    {
        var connection = new RecordingConnection();
        await new LandingClient(connection).GetAsync(["personalplaylists", "chart"]);

        Assert.Equal("/landing3?blocks=personalplaylists%2Cchart", connection.Url);
    }

    [Fact]
    public void Deserializes_NewLandingModels()
    {
        const string json =
            """
            { "result": {
              "batchNumber": 1, "hasNextBatch": true, "pumpkin": false,
              "rows": [ { "rowId": "r1", "type": "playlists", "title": "T",
                "entities": [ { "type": "playlist", "data": { "uid": 1, "kind": 2, "title": "Mix" } } ] } ]
            } }
            """;
        var feed = JsonSerializer.Deserialize(json, YandexMusicJson.TypeInfo<ApiResponse<InfiniteFeed>>())!.Result!;
        Assert.Equal(1, feed.BatchNumber);
        Assert.Equal("Mix", feed.Rows![0].Entities![0].Data!.Title);

        const string genreJson =
            """ { "result": { "genres": [ { "id": "rock", "title": "Rock" } ] } } """;
        var genres = JsonSerializer.Deserialize(genreJson, YandexMusicJson.TypeInfo<ApiResponse<FeedWizardGenres>>())!.Result!;
        Assert.Equal("Rock", Assert.Single(genres.Genres!).Title);

        const string artistsJson =
            """ { "result": { "artists": [ { "id": 7, "name": "A" } ], "likedArtists": ["7", 8] } } """;
        var wizardArtists = JsonSerializer.Deserialize(artistsJson, YandexMusicJson.TypeInfo<ApiResponse<FeedWizardArtists>>())!.Result!;
        Assert.Equal("A", wizardArtists.Artists![0].Name);
        Assert.Equal(["7", "8"], wizardArtists.LikedArtists!);

        const string topJson =
            """ { "result": { "genre": "rock", "artists": [ { "artist": { "id": 1, "name": "A" }, "popularTracks": [] } ] } } """;
        var top = JsonSerializer.Deserialize(topJson, YandexMusicJson.TypeInfo<ApiResponse<TopByGenre>>())!.Result!;
        Assert.Equal("A", top.Artists![0].Artist!.Name);

        const string personalJson =
            """ { "result": { "artists": [ { "artist": { "id": 1, "name": "A" }, "listenTimeSeconds": 3600, "top": { "position": 1, "progress": "up", "shift": 2 } } ] } } """;
        var personal = JsonSerializer.Deserialize(personalJson, YandexMusicJson.TypeInfo<ApiResponse<PersonalTopArtists>>())!.Result!;
        Assert.Equal(3600L, personal.Artists![0].ListenTimeSeconds);
        Assert.Equal(1, personal.Artists[0].Top!.Position);
    }

    [Fact]
    public void TagHelpers_BuildImageUrlAndPlaylistIds()
    {
        var tag = new Tag { Id = "rock", Value = "rock", Name = "Rock", OgDescription = "d", OgImage = "avatars.example/%%" };
        Assert.Equal("https://avatars.example/50x50", tag.GetOgImageUrl("50x50"));
        Assert.Equal("https://cdn.example/img.png", new Tag { OgImage = "https://cdn.example/img.png" }.GetOgImageUrl());
        Assert.Equal(string.Empty, new Tag().GetOgImageUrl());

        var result = new TagResult { Ids = [new PlaylistId { Uid = 10, Kind = 20 }, new PlaylistId { Uid = 30, Kind = 40 }] };
        Assert.Equal(["10:20", "30:40"], result.PlaylistIds);
    }

    private static JsonElement Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}
