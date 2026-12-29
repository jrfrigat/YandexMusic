using System.Text.Json;
using YandexMusic.Http;
using YandexMusic.Models.DynamicPages;
using YandexMusic.Models.Informers;
using YandexMusic.Models.Promo;
using YandexMusic.Models.Recap;
using YandexMusic.Models.Wheel;
using YandexMusic.Models.Wizard;
using YandexMusic.Models.Words;
using YandexMusic.Serialization;
using Xunit;

namespace YandexMusic.Tests;

/// <summary>
/// Verifies deserialization of representative models of the dynamic pages, informers, promo,
/// recap, wheel, wizard and words domains, including the tolerant converters they rely on.
/// </summary>
public sealed class ShowcaseModelTests
{
    [Fact]
    public void Deserializes_DynamicPageTriggersAndFlexibleBooleans()
    {
        const string json =
            """
            { "result": { "triggers": [ { "anchorId": "a1", "triggers": [ {
              "screenId": "s1", "feedbackToken": "t1", "anchorId": "a1",
              "data": { "title": "Hello", "text": "World", "bgUrl": "https://bg", "isModal": 1, "withShadow": "true",
                "card": { "type": "div" },
                "buttons": [ { "text": "Go", "color": "#fff", "action": { "id": "x", "type": "deeplink", "value": "app://x", "communicationId": "c" } } ] },
              "meta": { "notificationId": "n1", "uiType": "banner", "hasTabDot": true, "showAfter": 10, "showBefore": 20 }
            } ] } ] } }
            """;

        var triggers = JsonSerializer.Deserialize(json, YandexMusicJson.TypeInfo<ApiResponse<DynamicPageTriggers>>())!.Result!;
        var trigger = triggers.Triggers![0].Triggers![0];

        Assert.Equal("s1", trigger.ScreenId);
        Assert.Equal("Hello", trigger.Data!.Title);
        Assert.True(trigger.Data.IsModal);
        Assert.True(trigger.Data.WithShadow);
        Assert.True(trigger.Data.Card!.ContainsKey("type"));
        Assert.Equal("app://x", trigger.Data.Buttons![0].Action!.Value);
        Assert.Equal("c", trigger.Data.Buttons[0].Action!.CommunicationId);
        Assert.Equal(10, trigger.Meta!.ShowAfter);
        Assert.Equal(20, trigger.Meta.ShowBefore);
        Assert.True(trigger.Meta.HasTabDot);
    }

    [Fact]
    public void Deserializes_DynamicPageScreenAndSplash()
    {
        const string screenJson =
            """
            { "result": { "layout": "div", "div": { "card": { "type": "container" }, "templates": { "t": { "a": 1 } } } } }
            """;
        const string splashJson =
            """
            { "result": { "screenId": "sp", "data": { "div": { "card": {} } }, "rule": { "type": "timeout", "timeoutMs": 500 }, "durationMs": 1000, "isVibrationEnabled": false } }
            """;

        var screen = JsonSerializer.Deserialize(screenJson, YandexMusicJson.TypeInfo<ApiResponse<DynamicPageScreen>>())!.Result!;
        var splash = JsonSerializer.Deserialize(splashJson, YandexMusicJson.TypeInfo<ApiResponse<SplashScreen>>())!.Result!;

        Assert.Equal("div", screen.Layout);
        Assert.Equal("container", screen.Div!.Card!["type"].GetString());
        Assert.Equal("sp", splash.ScreenId);
        Assert.Equal(500, splash.Rule!.TimeoutMs);
        Assert.Equal(1000, splash.DurationMs);
        Assert.False(splash.IsVibrationEnabled);
    }

    [Fact]
    public void Deserializes_PlayerInformersWithDonation()
    {
        const string json =
            """
            { "result": { "informers": [ {
              "indexInBatch": 0, "artistId": "7",
              "informer": { "type": "donation", "informerData": { "text": "Tip", "linkUrl": "https://l", "image": { "url": "https://i", "isTintable": true } },
                "donationData": { "artistId": 42, "tipUrl": "https://tip", "goal": { "title": "Goal" } } },
              "analyticsPayload": { "segment": "seg" }
            } ] } }
            """;

        var informers = JsonSerializer.Deserialize(json, YandexMusicJson.TypeInfo<ApiResponse<PlayerInformers>>())!.Result!;
        var entry = informers.Informers![0];

        Assert.Equal("7", entry.ArtistId);
        Assert.Equal("Tip", entry.Informer!.InformerData!.Text);
        Assert.True(entry.Informer.InformerData.Image!.IsTintable);
        Assert.Equal("42", entry.Informer.DonationData!.ArtistId);
        Assert.Equal("Goal", entry.Informer.DonationData.Goal!.Title);
        Assert.Equal("seg", entry.AnalyticsPayload!.Segment);
    }

    [Fact]
    public void Deserializes_PromoBannersAndCards()
    {
        const string bannersJson =
            """
            { "result": { "albumBanners": [ {
              "album": { "id": 1, "title": "Album" }, "artists": [ { "id": 2, "name": "Artist" } ], "cover": { "uri": "cover/%%" },
              "coverContentMode": "fit", "advertiserArtistId": "9",
              "playbackParams": { "yclid": "y1", "utm": { "utmSource": "s", "utmCampaign": "c" } },
              "reporting": { "clickUrl": "https://click" }, "adImpressions": { "url": "https://imp", "timeMs": 100 }
            } ], "reporting": { "blockRender": { "url": "https://render" }, "blockImpression": { "url": "https://block" } } } }
            """;
        const string cardsJson =
            """
            { "result": { "cards": [ { "coverType": "wave", "backgroundImageUrl": "https://bg", "buttonAccentColor": "#000",
              "customWave": { "title": "Wave", "station": "user:onyourwave", "imageUrl": "https://w" },
              "actionButton": { "title": "Open", "coverUrl": "https://c", "deeplink": "app://open" } } ] } }
            """;

        var banners = JsonSerializer.Deserialize(bannersJson, YandexMusicJson.TypeInfo<ApiResponse<PromoBanners>>())!.Result!;
        var banner = banners.AlbumBanners![0];
        Assert.Equal("Album", banner.Album!.Title);
        Assert.Equal("Artist", banner.Artists![0].Name);
        Assert.Equal("fit", banner.CoverContentMode);
        Assert.Equal("s", banner.PlaybackParams!.Utm!.UtmSource);
        Assert.Equal("https://click", banner.Reporting!.ClickUrl);
        Assert.Equal(100, banner.AdImpressions!.TimeMs);
        Assert.Equal("https://render", banners.Reporting!.BlockRender!.Url);

        var cards = JsonSerializer.Deserialize(cardsJson, YandexMusicJson.TypeInfo<ApiResponse<PromoCards>>())!.Result!;
        var card = cards.Cards![0];
        Assert.Equal("wave", card.CoverType);
        Assert.Equal("Wave", card.CustomWave!.Title);
        Assert.Equal("app://open", card.ActionButton!.Deeplink);
    }

    [Fact]
    public void Deserializes_RecapSlides()
    {
        const string json =
            """
            { "result": { "logo": "https://logo", "logos": { "card": "https://card" }, "isStories": false, "slides": [ {
              "id": "slide-1", "promoLogo": "https://promo", "stopTrailerOnEnter": true,
              "background": { "bgImageUrl": "https://bg", "videoLoopEnabled": true },
              "button": { "type": "next", "data": { "title": "Next", "bgColor": "#111", "action": { "deeplink": "app://next" } } },
              "content": { "type": "stats", "data": { "title": "Year", "showOrder": true, "verticalAlignment": "center",
                "blocks": [ { "type": "text", "text": "Hi", "maxLines": 2, "value": 3, "textStyle": { "font": "Arial", "fontSize": { "type": "px", "value": 12.5 }, "lineHeightMultiplier": 1.2, "textAlign": "center", "color": "#fff" }, "margin": { "left": 1, "top": 2 }, "size": { "type": "px", "width": 10, "height": 20 } } ],
                "images": [ { "rectangle": { "x": 1, "y": 2, "width": 3, "height": 4 }, "image": { "type": "img", "cover": "c", "shape": "circle" } } ] },
                "disclaimer": { "text": "Legal", "textColor": "#999" } },
              "meta": { "color": "#fff", "animationDelay": 0.5 },
              "states": [ { "id": "st1", "type": "main", "advance": "auto", "progressPercent": 50.0, "buttonHidden": false,
                "animation": { "type": "fade", "delayMs": 10, "durationMs": 20 },
                "video": { "type": "mp4", "fromMs": 0, "toMs": 1000, "positionMs": 5 },
                "backwardEntry": { "type": "none" }, "userActionsDuringTransition": { "forward": { "type": "tap" } } } ]
            } ] } }
            """;

        var recap = JsonSerializer.Deserialize(json, YandexMusicJson.TypeInfo<ApiResponse<RecapSlides>>())!.Result!;
        var slide = recap.Slides![0];

        Assert.Equal("slide-1", slide.Id);
        Assert.True(slide.Background!.VideoLoopEnabled);
        Assert.Equal("app://next", slide.Button!.Data!.Action!.Deeplink);
        var block = slide.Content!.Data!.Blocks![0];
        Assert.Equal(3, block.Value);
        Assert.Equal(12.5, block.TextStyle!.FontSize!.Value);
        Assert.Equal(1.2, block.TextStyle.LineHeightMultiplier);
        Assert.Equal(2, block.Margin!.Top);
        Assert.Equal("circle", slide.Content.Data.Images![0].Image!.Shape);
        Assert.Equal("Legal", slide.Content.Disclaimer!.Text);
        Assert.Equal(0.5, slide.Meta!.AnimationDelay);
        var state = slide.States![0];
        Assert.Equal(50.0, state.ProgressPercent);
        Assert.Equal(20, state.Animation!.DurationMs);
        Assert.Equal(1000, state.Video!.ToMs);
        Assert.Equal("tap", state.UserActionsDuringTransition!.Forward!.Type);
    }

    [Fact]
    public void Deserializes_Wheel()
    {
        const string json =
            """
            { "result": { "wheelId": "w1", "items": [ {
              "id": "i1", "type": "album", "style": "big", "description": "desc",
              "data": { "id": "p1", "title": "Title", "wave": { "name": "Wave", "seeds": ["s1"], "stationId": "st" },
                "album": { "id": 5, "title": "Al" }, "artists": [ { "id": 6, "name": "Ar" } ],
                "resumeFrom": { "trackId": "t1", "startPositionSec": 12.5 },
                "action": { "deeplink": "app://a", "weblink": "https://a" }, "cover": { "uri": "c/%%" }, "color": "#abc" }
            } ] } }
            """;

        var wheel = JsonSerializer.Deserialize(json, YandexMusicJson.TypeInfo<ApiResponse<Wheel>>())!.Result!;
        var data = wheel.Items![0].Data!;

        Assert.Equal("w1", wheel.WheelId);
        Assert.Equal("Title", data.Title);
        Assert.Equal("Wave", data.Wave!.Name);
        Assert.Equal("Al", data.Album!.Title);
        Assert.Equal("Ar", data.Artists![0].Name);
        Assert.Equal(12.5, data.ResumeFrom!.StartPositionSec);
        Assert.Equal("app://a", data.Action!.Deeplink);
        Assert.Equal("c/%%", data.Cover!.Uri);
        Assert.Equal("#abc", data.Color);
    }

    [Fact]
    public void Deserializes_WizardModelsWithMixedLikedArtistIds()
    {
        const string initialJson =
            """
            { "result": { "likedArtists": [ 42, "7" ], "pumpkin": false,
              "genres": [ { "id": "all", "title": "All" } ],
              "artists": [ { "id": "7", "name": "Ar", "coordinate": { "x": 1, "y": 2 }, "genres": [ { "id": "rock", "title": "Rock" } ], "hasTrailer": true } ],
              "progress": { "text": "Pick", "type": "grid", "minArtistsForPassedWizard": 3, "countOfLikedArtists": 1, "upperBoundOfLikes": 50, "passBoundOfLikes": 10, "wizardFinished": false } } }
            """;
        const string statusJson =
            """
            { "result": { "needToPassWizard": true, "needToPassOnRelogin": false, "needToPassOnTabs": true } }
            """;

        var initial = JsonSerializer.Deserialize(initialJson, YandexMusicJson.TypeInfo<ApiResponse<WizardInitialArtists>>())!.Result!;
        var status = JsonSerializer.Deserialize(statusJson, YandexMusicJson.TypeInfo<ApiResponse<YandexMusic.Models.Wizard.WizardV3Status>>())!.Result!;

        Assert.Equal(["42", "7"], initial.LikedArtists);
        Assert.Equal(2, initial.Artists![0].Coordinate!.Y);
        Assert.Equal("Rock", initial.Artists[0].Genres![0].Title);
        Assert.Equal(50, initial.Progress!.UpperBoundOfLikes);
        Assert.Equal("All", initial.Genres![0].Title);
        Assert.True(status.NeedToPassWizard);
        Assert.False(status.NeedToPassOnRelogin);
        Assert.True(status.NeedToPassOnTabs);
    }

    [Fact]
    public void Deserializes_WordsCardsAndBigCards()
    {
        const string cardsJson =
            """
            { "result": [ { "id": "t1", "type": "track", "cards": [ { "feedbackState": "none", "card": {
              "id": "c1", "text": "Fact", "tags": ["tag"], "bigCardIds": ["b1"],
              "action": { "title": "Open", "link": "https://l", "viewBrowser": true },
              "sources": [ { "title": "Src", "url": "https://s", "faviconUrl": "https://f", "payload": { "type": "alice", "data": { "replicaText": "Hi" } } } ],
              "analyticPayload": { "objectType": "track", "objectId": "t1" } } } ] } ] }
            """;
        const string bigJson =
            """
            { "result": [ { "id": "b1", "text": "Big", "actions": [ { "title": "A", "url": "https://a" } ] } ] }
            """;

        var cards = JsonSerializer.Deserialize(cardsJson, YandexMusicJson.TypeInfo<ApiResponse<List<TrackWordsCards>>>())!.Result!;
        var card = cards[0].Cards![0].Card!;
        Assert.Equal("Fact", card.Text);
        Assert.True(card.Action!.ViewBrowser);
        Assert.Equal("Hi", card.Sources![0].Payload!.Data!.ReplicaText);
        Assert.Equal("track", card.AnalyticPayload!.ObjectType);

        var bigCards = JsonSerializer.Deserialize(bigJson, YandexMusicJson.TypeInfo<ApiResponse<List<WordsBigCard>>>())!.Result!;
        Assert.Equal("Big", bigCards[0].Text);
        Assert.Equal("https://a", bigCards[0].Actions![0].Url);
    }
}
