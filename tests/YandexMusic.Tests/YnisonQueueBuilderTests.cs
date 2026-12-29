using System.Net;
using System.Text;
using YandexMusic.Authentication;
using YandexMusic.Exceptions;
using YandexMusic.Ynison;
using Xunit;

namespace YandexMusic.Tests;

/// <summary>
/// Verifies the queue builder and wave continuation against scripted REST responses: albums,
/// playlists, artists, similar tracks and waves, including unavailable track skipping.
/// </summary>
public sealed class YnisonQueueBuilderTests
{
    [Fact]
    public async Task AlbumSource_BuildsQueueAndSkipsUnavailableTracks()
    {
        const string album =
            """
            {"result":{"id":"42","title":"Album","volumes":[[
              {"id":"1","title":"First","available":true,"durationMs":1200,"albums":[{"id":"42"}]},
              {"id":"2","title":"Hidden","available":false,"albums":[{"id":"42"}]},
              {"id":"3","title":"Third","available":true,"albums":[{"id":"42"}]}
            ]]}}
            """;
        using var handler = new RouteHandler(req => req.RequestUri!.AbsolutePath == "/albums/42/with-tracks" ? album : null);
        using var http = CreateHttp(handler);
        using var client = new YandexMusicClient(http, new AuthSession("device-1"));
        var builder = new QueueBuilder(client);

        var queue = await builder.BuildAsync(Source.Album("42"), new StartOptions());

        Assert.Equal(2, queue.Items.Count);
        Assert.Equal(["1", "3"], queue.Items.Select(item => item.Id));
        Assert.All(queue.Items, item => Assert.Equal("42", item.AlbumId));
        Assert.Equal(SourceType.Album, queue.Source!.Type);
        Assert.Equal(0, queue.CurrentIndex);
        Assert.Equal(QueueType.Tracks, queue.Type);
    }

    [Fact]
    public async Task PlaylistSource_LoadsMissingTracksAndKeepsOrder()
    {
        const string playlist =
            """
            {"result":{"uid":10,"kind":3,"title":"Mix","tracks":[
              {"id":"1","albumId":"10","track":{"id":"1","title":"Embedded","available":true,"albums":[{"id":"10"}]}},
              {"id":"2","albumId":"20"}
            ]}}
            """;
        const string tracks =
            """
            {"result":[{"id":"2","title":"Loaded","available":true,"albums":[{"id":"20"}]}]}
            """;
        using var handler = new RouteHandler(req =>
            req.RequestUri!.AbsolutePath == "/users/10/playlists/3"
                ? playlist
                : req.RequestUri.AbsolutePath == "/tracks" ? tracks : null);
        using var http = CreateHttp(handler);
        using var client = new YandexMusicClient(http, new AuthSession("device-1"));
        var builder = new QueueBuilder(client);

        var queue = await builder.BuildAsync(Source.Playlist("10:3"), new StartOptions());

        Assert.Equal(["1", "2"], queue.Items.Select(item => item.Id));
        Assert.Equal("Embedded", queue.Items[0].Title);
        Assert.Equal("Loaded", queue.Items[1].Title);
        Assert.Equal("20", queue.Items[1].AlbumId);
        Assert.Equal(SourceType.Playlist, queue.Source!.Type);
    }

    [Fact]
    public async Task PlaylistFilter_IsUnsupported()
    {
        using var handler = new RouteHandler(_ => null);
        using var http = CreateHttp(handler);
        using var client = new YandexMusicClient(http, new AuthSession("device-1"));
        var builder = new QueueBuilder(client);

        await Assert.ThrowsAsync<YandexMusicYnisonUnsupportedException>(
            () => builder.BuildAsync(Source.Playlist("10:3", filterId: "rock"), new StartOptions()));
    }

    [Fact]
    public async Task ArtistSource_FetchesIdsThenTracksInOrder()
    {
        const string ids = """{"result":["1","2"]}""";
        const string tracks =
            """
            {"result":[
              {"id":"1","title":"One","available":true,"albums":[{"id":"5"}]},
              {"id":"2","title":"Two","available":true,"albums":[{"id":"5"}]}
            ]}
            """;
        using var handler = new RouteHandler(req =>
            req.RequestUri!.AbsolutePath == "/artists/7/track-ids"
                ? ids
                : req.RequestUri.AbsolutePath == "/tracks" ? tracks : null);
        using var http = CreateHttp(handler);
        using var client = new YandexMusicClient(http, new AuthSession("device-1"));
        var builder = new QueueBuilder(client);

        var queue = await builder.BuildAsync(Source.Artist("7"), new StartOptions());

        Assert.Equal(["1", "2"], queue.Items.Select(item => item.Id));
        Assert.Equal(SourceType.Artist, queue.Source!.Type);
    }

    [Fact]
    public async Task SimilarTracksSource_BuildsQueue()
    {
        const string similar =
            """
            {"result":{"similarTracks":[
              {"id":"8","title":"Sim","available":true,"albums":[{"id":"9"}]}
            ]}}
            """;
        using var handler = new RouteHandler(req =>
            req.RequestUri!.AbsolutePath == "/tracks/5/similar" ? similar : null);
        using var http = CreateHttp(handler);
        using var client = new YandexMusicClient(http, new AuthSession("device-1"));
        var builder = new QueueBuilder(client);

        var queue = await builder.BuildAsync(Source.SimilarTracks("5"), new StartOptions());

        var item = Assert.Single(queue.Items);
        Assert.Equal("8", item.Id);
        Assert.Equal(SourceType.SimilarTracks, queue.Source!.Type);
    }

    [Fact]
    public async Task WaveSource_CreatesSessionAndKeepsRecommendations()
    {
        const string session =
            """
            {"result":{"radioSessionId":"sess-1","batchId":"b1","sequence":[
              {"track":{"id":"10","title":"Wave","available":true,"albums":[{"id":"100"}]}},
              {"track":{"id":"11","title":"Next","available":true,"albums":[{"id":"100"}]}}
            ]}}
            """;
        using var handler = new RouteHandler(req => req.RequestUri!.AbsolutePath == "/rotor/session/new" ? session : null);
        using var http = CreateHttp(handler);
        using var client = new YandexMusicClient(http, new AuthSession("device-1"));
        var builder = new QueueBuilder(client);

        var queue = await builder.BuildAsync(Source.Wave(["user:onyourwave"]), new StartOptions());

        Assert.Single(queue.Items);
        Assert.Equal("10", queue.Items[0].Id);
        Assert.Equal("b1", queue.Items[0].BatchId);
        Assert.NotNull(queue.Wave);
        Assert.Equal("sess-1", queue.Wave!.SessionId);
        Assert.Equal(["user:onyourwave"], queue.Wave.Seeds);
        Assert.Equal("11", Assert.Single(queue.Wave.Recommended).Id);
        Assert.Equal(0, queue.CurrentIndex);
        Assert.Equal(0, queue.LiveIndex);
    }

    [Fact]
    public async Task ExtendAsync_RequestsNextWaveBatch()
    {
        const string next =
            """
            {"result":{"batchId":"b2","sequence":[
              {"track":{"id":"11","title":"Next","available":true,"albums":[{"id":"100"}]}}
            ]}}
            """;
        using var handler = new RouteHandler(req => req.RequestUri!.AbsolutePath == "/rotor/session/sess-1/tracks" ? next : null);
        using var http = CreateHttp(handler);
        using var client = new YandexMusicClient(http, new AuthSession("device-1"));
        var builder = new QueueBuilder(client);
        var queue = Queue.FromItems(
            [new QueueItem { Id = "10", AlbumId = "100", Title = "Wave" }],
            Source.Wave(["user:onyourwave"]),
            wave: new WaveSession("sess-1") { Seeds = ["user:onyourwave"] });

        var extended = await builder.ExtendAsync(queue);

        var item = Assert.Single(extended);
        Assert.Equal("11", item.Id);
        Assert.Equal("b2", item.BatchId);
    }

    private static HttpClient CreateHttp(HttpMessageHandler handler)
        => new(handler, disposeHandler: false)
        {
            BaseAddress = new Uri("https://api.music.yandex.net"),
        };

    private sealed class RouteHandler(Func<HttpRequestMessage, string?> route) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = route(request)
                ?? throw new InvalidOperationException($"Unexpected request: {request.Method} {request.RequestUri}");
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            });
        }
    }
}
