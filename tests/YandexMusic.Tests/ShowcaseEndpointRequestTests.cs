using System.Text.Json;
using YandexMusic.Endpoints;
using YandexMusic.Models.Informers;
using YandexMusic.Models.Promo;
using YandexMusic.Models.Wheel;
using YandexMusic.Models.Wizard;
using YandexMusic.Models.Words;
using YandexMusic.Tests.Infrastructure;
using Xunit;

namespace YandexMusic.Tests;

/// <summary>
/// Verifies the exact requests of the dynamic pages, informers, promo, recap, wheel, wizard and
/// words endpoints: paths, verbs, query parameters and JSON bodies.
/// </summary>
public sealed class ShowcaseEndpointRequestTests
{
    private static readonly JsonElement EmptyObject = CreateEmptyObject();

    [Fact]
    public async Task DynamicPages_TriggersV3_SendsAnchorIdsAndTargetDomain()
    {
        var connection = new RecordingConnection();
        var client = new DynamicPagesClient(connection);

        await client.GetTriggersV3Async(
            ["a", "b"],
            new Dictionary<string, IReadOnlyList<string>> { ["music"] = ["x", "y"] });

        Assert.Equal(HttpMethod.Post, connection.Method);
        Assert.Equal("/dynamic-pages/v3/trigger/polling", connection.Url);
        Assert.Equal("""{"anchorIds":["a","b"],"targetDomain":{"music":["x","y"]}}""", connection.Body);
    }

    [Fact]
    public async Task DynamicPages_TriggerShownV3_PostsFeedbackTokenAndReturnsTrue()
    {
        var connection = new RecordingConnection { NextResult = EmptyObject };
        var client = new DynamicPagesClient(connection);

        var result = await client.SendTriggerShownV3Async("token-1");

        Assert.True(result);
        Assert.Equal(HttpMethod.Post, connection.Method);
        Assert.Equal("/dynamic-pages/v3/trigger/shown", connection.Url);
        Assert.Equal("""{"feedbackToken":"token-1"}""", connection.Body);
    }

    [Fact]
    public async Task DynamicPages_PromoCodeStatusAndConsume_PostTheirParameters()
    {
        var connection = new RecordingConnection();
        var client = new DynamicPagesClient(connection);

        await client.GetPromoCodeStatusAsync("variant-1");
        Assert.Equal(HttpMethod.Post, connection.Method);
        Assert.Equal("/dynamic-pages/promocodes/status", connection.Url);
        Assert.Equal("""{"variantTag":"variant-1"}""", connection.Body);

        await client.ConsumePromoCodeAsync("session-1");
        Assert.Equal("/dynamic-pages/promocodes/consume", connection.Url);
        Assert.Equal("""{"sessionId":"session-1"}""", connection.Body);
    }

    [Fact]
    public async Task DynamicPages_ScreenAndTrigger_EscapePathSegments()
    {
        var connection = new RecordingConnection();
        var client = new DynamicPagesClient(connection);

        await client.GetScreenAsync("s 1");
        Assert.Equal("/dynamic-pages/div-screens/s%201", connection.Url);

        await client.GetTriggerAsync("anchor:1");
        Assert.Equal("/dynamic-pages/trigger/polling/anchor%3A1", connection.Url);
    }

    [Fact]
    public async Task Informers_GetPlayerInformers_SerializesTracksAndLocations()
    {
        var connection = new RecordingConnection();
        var client = new InformersClient(connection);

        await client.GetPlayerInformersAsync(
            [
                new PlayerInformerTrack { TrackId = "1", ArtistIds = ["10", "11"], AlbumId = "5" },
                new PlayerInformerTrack { TrackId = "2" },
            ],
            locations: "moscow");

        Assert.Equal(HttpMethod.Post, connection.Method);
        Assert.Equal("/player-informers?locations=moscow", connection.Url);
        Assert.Equal(
            """{"tracks":[{"trackId":"1","artistIds":["10","11"],"albumId":"5"},{"trackId":"2"}]}""",
            connection.Body);
    }

    [Fact]
    public async Task Promo_EndpointsBuildQueriesAndBodies()
    {
        var connection = new RecordingConnection();
        var client = new PromoClient(connection);

        await client.GetAlbumAsync("42", "camp");
        Assert.Equal(HttpMethod.Get, connection.Method);
        Assert.Equal("/promo/albums/42?campaignId=camp", connection.Url);

        connection.NextResult = EmptyObject;
        Assert.True(await client.SendFeedbackAsync("skip", yclid: "y", campaignId: "c", trackId: "7"));
        Assert.Equal(HttpMethod.Post, connection.Method);
        Assert.Equal("/promo/feedback", connection.Url);
        Assert.Equal("""{"reaction":"skip","yclid":"y","campaignId":"c","trackId":"7"}""", connection.Body);

        connection.NextResult = new PromoBanners();
        _ = await client.GetBlockBannersAsync(deduplicateNewReleases: true, impId: "imp 1");
        Assert.Equal("/promo/block/banners?deduplicateNewReleases=true&impId=imp%201", connection.Url);

        _ = await client.GetBlockBannersAsync(deduplicateNewReleases: false);
        Assert.Equal("/promo/block/banners?deduplicateNewReleases=false", connection.Url);

        connection.NextResult = new PromoCards();
        _ = await client.GetCardsAsync("cards:1");
        Assert.Equal("/rewind/cards/promo/cards%3A1", connection.Url);
    }

    [Fact]
    public async Task Recap_EndpointsUseTheirPathsAndEscapeIds()
    {
        var connection = new RecordingConnection();
        var client = new RecapClient(connection);

        await client.GetUserAsync();
        Assert.Equal("/recap-slides/user", connection.Url);

        await client.GetKidsAsync();
        Assert.Equal("/recap-slides/kids", connection.Url);

        await client.GetArtistAsync("a 1");
        Assert.Equal("/recap-slides/artist/a%201", connection.Url);

        await client.GetPodcastAsync("p:1");
        Assert.Equal("/recap-slides/podcast/p%3A1", connection.Url);

        await client.GetSpecialAsync("campaign-1");
        Assert.Equal("/recap-slides/special/campaign-1", connection.Url);
    }

    [Fact]
    public async Task Wheel_GetUsesEmptyContextByDefault()
    {
        var connection = new RecordingConnection();
        var client = new WheelClient(connection);

        await client.GetAsync();

        Assert.Equal(HttpMethod.Post, connection.Method);
        Assert.Equal("/wheel/new", connection.Url);
        Assert.Equal("""{"context":{"type":"EMPTY"},"feedbacks":[]}""", connection.Body);
    }

    [Fact]
    public async Task Wheel_GetSerializesContextAndFeedbacks()
    {
        var connection = new RecordingConnection();
        var client = new WheelClient(connection);

        await client.GetAsync(
            new WheelContext
            {
                Type = "ALBUM",
                Data = new WheelContextData { Id = "5", PlaylistUuid = "uuid", Seeds = ["s1"] },
            },
            [
                new WheelFeedback
                {
                    WheelId = "w1",
                    Timestamp = 1234,
                    EventType = "click",
                    Item = new WheelFeedbackItem { Type = "track", Id = "1" },
                    Position = 2,
                },
            ]);

        Assert.Equal(
            """{"context":{"type":"ALBUM","data":{"id":"5","playlistUuid":"uuid","seeds":["s1"]}},"feedbacks":[{"wheelId":"w1","timestamp":1234,"eventType":"click","item":{"type":"track","id":"1"},"position":2}]}""",
            connection.Body);
    }

    [Fact]
    public async Task Wheel_SendFeedbacks_PostsAndReturnsTrue()
    {
        var connection = new RecordingConnection { NextResult = EmptyObject };
        var client = new WheelClient(connection);

        var result = await client.SendFeedbacksAsync(
            [new WheelFeedback { WheelId = "w1", EventType = "show" }]);

        Assert.True(result);
        Assert.Equal("/wheel/feedbacks", connection.Url);
        Assert.Equal("""{"feedbacks":[{"wheelId":"w1","eventType":"show"}]}""", connection.Body);
    }

    [Fact]
    public async Task Wizard_StatusAndInitialArtists_BuildQueryAndBody()
    {
        var connection = new RecordingConnection();
        var client = new WizardClient(connection);

        await client.GetStatusAsync("player");
        Assert.Equal("/wizard3/is-need-to-pass?entryPoint=player", connection.Url);

        await client.GetInitialArtistsAsync();
        Assert.Equal(HttpMethod.Post, connection.Method);
        Assert.Equal("/wizard3/initial-artists", connection.Url);
        Assert.Equal("""{"genre":"all","matrixWidth":9,"matrixHeight":9,"wizardType":"VERTICAL"}""", connection.Body);
    }

    [Fact]
    public async Task Wizard_SimilarArtistsAndLikes_SerializeSelectedArtists()
    {
        var connection = new RecordingConnection();
        var client = new WizardClient(connection);
        var selected = new WizardSelectedArtist { Id = "7", Coordinate = new WizardCoordinate { X = 1, Y = 2 } };

        await client.GetSimilarArtistsAsync([selected]);
        Assert.Equal(
            """{"genre":"all","currentArtists":[{"id":"7","coordinate":{"x":1,"y":2}}],"wizardType":"VERTICAL"}""",
            connection.Body);

        await client.GetSimilarArtistsByTapAsync(selected, [selected], genre: "rock");
        Assert.Equal("/wizard3/similar-artists-by-tap", connection.Url);
        Assert.Equal(
            """{"genre":"rock","selectedArtist":{"id":"7","coordinate":{"x":1,"y":2}},"currentArtists":[{"id":"7","coordinate":{"x":1,"y":2}}],"wizardType":"VERTICAL"}""",
            connection.Body);

        await client.LikeAsync("7");
        Assert.Equal("/wizard3/like", connection.Url);
        Assert.Equal("""{"selectedArtist":"7"}""", connection.Body);

        await client.UnlikeAsync("8");
        Assert.Equal("/wizard3/unlike", connection.Url);
        Assert.Equal("""{"selectedArtist":"8"}""", connection.Body);
    }

    [Fact]
    public async Task Wizard_CloseAndFinish_UseTheirVerbsAndReturnTrue()
    {
        var connection = new RecordingConnection { NextResult = EmptyObject };
        var client = new WizardClient(connection);

        Assert.True(await client.CloseAsync());
        Assert.Equal(HttpMethod.Put, connection.Method);
        Assert.Equal("/wizard3/close", connection.Url);

        Assert.True(await client.FinishAsync());
        Assert.Equal(HttpMethod.Get, connection.Method);
        Assert.Equal("/wizard3/finish", connection.Url);
    }

    [Fact]
    public async Task Words_GetCards_SerializesOptionalFiltersAndLocations()
    {
        var connection = new RecordingConnection { NextResult = new List<TrackWordsCards>() };
        var client = new WordsClient(connection);

        var result = await client.GetCardsAsync(
            ["1", "2"],
            viewedCards: ["c1"],
            viewedBigCards: [new WordsViewedBigCard { CardId = "c2", BigCardIds = ["b1"] }],
            actionProvider: "alice",
            seeds: ["user:onyourwave"],
            locations: "spb");

        Assert.Empty(result);
        Assert.Equal(HttpMethod.Post, connection.Method);
        Assert.Equal("/words/cards?locations=spb", connection.Url);
        Assert.Equal(
            """{"trackIds":["1","2"],"viewedCards":["c1"],"viewedBigCards":[{"cardId":"c2","bigCardIds":["b1"]}],"actionProvider":"alice","waveContext":{"seeds":["user:onyourwave"]}}""",
            connection.Body);
    }

    [Fact]
    public async Task Words_FeedbackAndBigCards_UseTheirVerbsAndBodies()
    {
        var connection = new RecordingConnection { NextResult = EmptyObject };
        var client = new WordsClient(connection);

        Assert.True(await client.SendCardFeedbackAsync(
            [new WordsCardFeedback { Id = "c1", BigCardId = "b1", FeedbackState = "like" }]));
        Assert.Equal(HttpMethod.Put, connection.Method);
        Assert.Equal("/words/cards/feedback", connection.Url);
        Assert.Equal("""{"feedback":[{"id":"c1","bigCardId":"b1","feedbackState":"like"}]}""", connection.Body);

        connection.NextResult = new List<WordsBigCard>();
        var bigCards = await client.GetBigCardsAsync(
            ["b1"],
            [new WordsBigCardContext { BigCardId = "b1", TrackId = "t1", CardId = "c1" }],
            "alice");

        Assert.Empty(bigCards);
        Assert.Equal(HttpMethod.Post, connection.Method);
        Assert.Equal("/words/big-cards", connection.Url);
        Assert.Equal(
            """{"bigCardIds":["b1"],"bigCardContexts":[{"bigCardId":"b1","trackId":"t1","cardId":"c1"}],"actionProvider":"alice"}""",
            connection.Body);
    }

    private static JsonElement CreateEmptyObject()
    {
        using var document = JsonDocument.Parse("{}");
        return document.RootElement.Clone();
    }
}
