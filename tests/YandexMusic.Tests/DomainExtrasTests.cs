using System.Text.Json;
using YandexMusic.Endpoints;
using YandexMusic.Http;
using YandexMusic.Models.Account;
using YandexMusic.Models.Albums;
using YandexMusic.Models.Artists;
using YandexMusic.Models.Concerts;
using YandexMusic.Models.Disclaimers;
using YandexMusic.Serialization;
using YandexMusic.Tests.Infrastructure;
using Xunit;

namespace YandexMusic.Tests;

/// <summary>
/// Verifies the new account, album, artist, concert and disclaimer endpoints: exact request shapes
/// and representative response models.
/// </summary>
public sealed class DomainExtrasTests
{
    [Fact]
    public async Task AccountAboutAndFamilyEndpoints_BuildExpectedRequests()
    {
        var connection = new RecordingConnection();
        var client = new AccountClient(connection);

        await client.GetAboutAsync();
        Assert.Equal(HttpMethod.Get, connection.Method);
        Assert.Equal("/account/about", connection.Url);

        await client.GetFamilyInviteInfoAsync("inv-1");
        Assert.Equal("/account/family/invite-info/inv-1/", connection.Url);

        Assert.True(await client.AcceptFamilyInviteAsync("inv-1"));
        Assert.Equal(HttpMethod.Post, connection.Method);
        Assert.Equal("/account/family/accept-invite/inv-1", connection.Url);
    }

    [Fact]
    public async Task AlbumExtras_BuildExpectedRequests()
    {
        var connection = new RecordingConnection();
        var client = new AlbumsClient(connection);

        await client.GetRelatedContentAsync("42");
        Assert.Equal("/albums/42/related-content", connection.Url);

        await client.GetExternalStreamingLinksAsync("42");
        Assert.Equal("/albums/42/external-streaming-links", connection.Url);

        await client.GetDonationAsync("42");
        Assert.Equal("/donation/albums/42", connection.Url);
    }

    [Fact]
    public async Task ArtistExtras_BuildExpectedRequests()
    {
        var connection = new RecordingConnection();
        var client = new ArtistsClient(connection);

        await client.GetFamiliarYouAsync("7", waveTracksLimit: 5, collectionAlbumsLimit: 2);
        Assert.Equal("/artists/7/familiar-you?waveTracksLimit=5&collectionAlbumsLimit=2", connection.Url);

        await client.GetFamiliarYouInfoAsync("7", withWaveInfo: false);
        Assert.Equal("/artists/7/familiar-you/info?withWaveInfo=false&withCollectionInfo=true", connection.Url);

        await client.GetSimilarBlockAsync("7");
        Assert.Equal("/artists/7/blocks/similar-artists", connection.Url);

        await client.GetPlayerInfoAsync(["7", "8"]);
        Assert.Equal(HttpMethod.Post, connection.Method);
        Assert.Equal("/artists/blocks/player-info", connection.Url);
        Assert.Equal("""{"artistIds":["7","8"]}""", connection.Body);
    }

    [Fact]
    public async Task ConcertExtras_BuildExpectedRequests()
    {
        var connection = new RecordingConnection();
        var client = new ConcertsClient(connection);

        await client.GetDetailsAsync("festival", "abc", ["1", "2"]);
        Assert.Equal(HttpMethod.Get, connection.Method);
        Assert.Equal("/concerts/details/festival/abc?locations=1,2", connection.Url);

        await client.GetByArtistsAsync(["7", "8"], ["1", "2"]);
        Assert.Equal(HttpMethod.Post, connection.Method);
        Assert.Equal("/concerts/landing/artists?locations=1,2", connection.Url);
        Assert.Equal("""{"artistIds":["7","8"]}""", connection.Body);
    }

    [Fact]
    public async Task Disclaimers_GetAllReturnsList()
    {
        var connection = new RecordingConnection
        {
            NextResult = new List<DisclaimerInfo> { new() { Id = "d1", Title = "Title" } },
        };

        var items = await new DisclaimersClient(connection).GetAllAsync();

        Assert.Equal(HttpMethod.Get, connection.Method);
        Assert.Equal("/disclaimers", connection.Url);
        Assert.Equal("d1", Assert.Single(items).Id);
    }

    [Fact]
    public void Deserializes_NewExistingDomainModels()
    {
        const string accountJson =
            """
            { "result": { "uid": 42, "login": "user", "hasPlus": true, "geoRegionIso": "RU", "options": ["a"] } }
            """;
        var about = JsonSerializer.Deserialize(accountJson, YandexMusicJson.TypeInfo<ApiResponse<AccountAbout>>())!.Result!;
        Assert.Equal(42L, about.Uid);
        Assert.True(about.HasPlus);
        Assert.Equal("RU", about.GeoRegionIso);

        const string albumJson =
            """
            { "result": {
              "blocks": [ { "id": "b1", "type": "similar", "title": "T", "authorIds": [1, 2], "albums": [ { "id": "5", "title": "A" } ] } ]
            } }
            """;
        var related = JsonSerializer.Deserialize(albumJson, YandexMusicJson.TypeInfo<ApiResponse<AlbumRelatedContent>>())!.Result!;
        var block = Assert.Single(related.Blocks!);
        Assert.Equal([1L, 2L], block.AuthorIds!);
        Assert.Equal("A", block.Albums![0].Title);

        const string linksJson =
            """
            { "result": {
              "albumId": 5,
              "links": [ { "service": { "name": "Spotify", "logoUrl": "https://l" }, "url": "https://s" } ]
            } }
            """;
        var links = JsonSerializer.Deserialize(linksJson, YandexMusicJson.TypeInfo<ApiResponse<ExternalStreamingLinks>>())!.Result!;
        Assert.Equal("Spotify", links.Links![0].Service!.Name);

        const string familiarJson =
            """
            { "result": {
              "wave": { "trackCount": 2, "tracks": [ { "id": "1", "title": "T" } ] },
              "collection": { "trackCount": 1, "albumCount": 1, "albums": [ { "id": "3", "title": "Al" } ] }
            } }
            """;
        var familiar = JsonSerializer.Deserialize(familiarJson, YandexMusicJson.TypeInfo<ApiResponse<ArtistFamiliarYou>>())!.Result!;
        Assert.Equal(2, familiar.Wave!.TrackCount);
        Assert.Equal("T", familiar.Wave.Tracks![0].Title);
        Assert.Equal("Al", familiar.Collection!.Albums![0].Title);

        const string similarBlockJson =
            """
            { "result": { "items": [ { "type": "artist", "data": { "artist": { "id": 1, "name": "A" }, "trailer": { "available": true } } } ] } }
            """;
        var similarBlock = JsonSerializer.Deserialize(similarBlockJson, YandexMusicJson.TypeInfo<ApiResponse<SimilarArtistsBlock>>())!.Result!;
        Assert.Equal("A", similarBlock.Items![0].Data!.Artist!.Name);
        Assert.True(similarBlock.Items[0].Data!.Trailer!.Available);

        const string playerInfoJson =
            """
            { "result": { "items": [ { "artist": { "id": 1, "name": "A" }, "description": "D", "donation": { "tipUrl": "https://t" } } ] } }
            """;
        var playerInfo = JsonSerializer.Deserialize(playerInfoJson, YandexMusicJson.TypeInfo<ApiResponse<ArtistsPlayerInfo>>())!.Result!;
        Assert.Equal("https://t", playerInfo.Items![0].Donation!.TipUrl);

        const string concertDetailsJson =
            """
            { "result": { "title": "Fest", "items": [ { "type": "concert_item", "data": { "minPrice": { "value": 1000, "currency": "RUB" } } } ] } }
            """;
        var details = JsonSerializer.Deserialize(concertDetailsJson, YandexMusicJson.TypeInfo<ApiResponse<ConcertDetails>>())!.Result!;
        Assert.Equal("Fest", details.Title);
        Assert.Equal(1000, details.Items![0].Data!.MinPrice!.Value);

        const string withConcertsJson =
            """
            { "result": { "items": [ { "artistId": 7, "concerts": [ { "concert": { "id": "c1", "concertTitle": "Show" } } ] } ] } }
            """;
        var withConcerts = JsonSerializer.Deserialize(withConcertsJson, YandexMusicJson.TypeInfo<ApiResponse<ArtistsWithConcerts>>())!.Result!;
        Assert.Equal(7L, withConcerts.Items![0].ArtistId);
        Assert.Equal("Show", withConcerts.Items[0].Concerts![0].Concert!.ConcertTitle);

        const string disclaimersJson =
            """
            { "result": [ { "id": "d1", "type": "foreign-agent", "title": "Title", "details": { "text": "T", "url": "https://u" } } ] }
            """;
        var disclaimers = JsonSerializer.Deserialize(disclaimersJson, YandexMusicJson.TypeInfo<ApiResponse<List<DisclaimerInfo>>>())!.Result!;
        Assert.Equal("https://u", Assert.Single(disclaimers).Details!.Url);
    }
}
