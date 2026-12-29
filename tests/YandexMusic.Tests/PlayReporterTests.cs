using System.Net;
using System.Text;
using System.Text.Json;
using YandexMusic.Authentication;
using YandexMusic.Exceptions;
using YandexMusic.Models.Tracks;
using YandexMusic.Ynison;
using Xunit;

namespace YandexMusic.Tests;

/// <summary>
/// Verifies the Ynison play reporter: start, skip and finish reports, wave feedback, inactive
/// silence, retry after a failure, podcast position saving and the outbox rules.
/// </summary>
public sealed class PlayReporterTests
{
    [Fact]
    public async Task Reporter_SendsStartAndFinishReportsForCatalogueTrack()
    {
        var sockets = PushSocketFactory.Connection(YnisonTestFrames.State(
            paused: false,
            progressMs: 0,
            durationMs: 10_000,
            items: [new TestItem("101", AlbumId: "100")],
            currentIndex: 0,
            playableFrom: ""));
        var handler = new RecordingHandler();
        await using var player = CreatePlayer(new PushSocketFactory(sockets), handler);
        var run = Task.Run(() => player.RunAsync());
        _ = await player.WaitForStateAsync(TimeSpan.FromSeconds(10));
        await YnisonTestWait.UntilAsync(() => handler.Loads.Count == 1);

        var recorder = new ApiRecorder();
        using var http = CreateHttp(recorder);
        using var client = new YandexMusicClient(http, new AuthSession("device-1"));
        using var reporter = CreateReporter(client, player, recorder);
        reporter.Start();
        reporter.PollForTest();
        await reporter.DeliverForTestAsync();

        var started = Assert.Single(Plays(recorder));
        Assert.Equal("test-from", started.GetProperty("from").GetString());
        Assert.Equal("101", started.GetProperty("trackId").GetString());
        Assert.Equal("100", started.GetProperty("albumId").GetString());
        Assert.Equal("playlist", started.GetProperty("context").GetString());
        Assert.Equal("100:1", started.GetProperty("contextItem").GetString());
        Assert.Equal("100:1", started.GetProperty("playlistId").GetString());
        Assert.Equal(0.0, started.GetProperty("totalPlayedSeconds").GetDouble());
        Assert.Equal(0.0, started.GetProperty("endPositionSeconds").GetDouble());
        Assert.Equal(10.0, started.GetProperty("trackLengthSeconds").GetDouble(), 3);
        var playId = started.GetProperty("playId").GetString();
        Assert.False(string.IsNullOrEmpty(playId));
        Assert.True(!started.TryGetProperty("changeReason", out var startReason) || startReason.ValueKind == JsonValueKind.Null);

        await player.ReportFinishedAsync();
        await reporter.DeliverForTestAsync();

        var plays = Plays(recorder);
        Assert.Equal(2, plays.Count);
        Assert.Equal("finish", plays[1].GetProperty("changeReason").GetString());
        Assert.Equal(playId, plays[1].GetProperty("playId").GetString());
        Assert.Equal("101", plays[1].GetProperty("trackId").GetString());
        Assert.Equal(10.0, plays[1].GetProperty("endPositionSeconds").GetDouble(), 3);
        Assert.Equal(10.0, plays[1].GetProperty("trackLengthSeconds").GetDouble(), 3);

        await FinishAsync(player, run);
    }

    [Fact]
    public async Task Reporter_ReportsSkipAndStartsTheNextTrack()
    {
        var sockets = PushSocketFactory.Connection(YnisonTestFrames.State(
            paused: false,
            progressMs: 0,
            durationMs: 10_000,
            items: [new TestItem("101", AlbumId: "100"), new TestItem("102", AlbumId: "200")],
            currentIndex: 0,
            playableFrom: ""));
        var handler = new RecordingHandler();
        await using var player = CreatePlayer(new PushSocketFactory(sockets), handler);
        var run = Task.Run(() => player.RunAsync());
        _ = await player.WaitForStateAsync(TimeSpan.FromSeconds(10));
        await YnisonTestWait.UntilAsync(() => handler.Loads.Count == 1);

        var recorder = new ApiRecorder();
        using var http = CreateHttp(recorder);
        using var client = new YandexMusicClient(http, new AuthSession("device-1"));
        using var reporter = CreateReporter(client, player, recorder);
        reporter.Start();
        reporter.PollForTest();
        await reporter.DeliverForTestAsync();

        await player.NextTrackAsync();
        await YnisonTestWait.UntilAsync(() => handler.Loads.Count == 2);
        await reporter.DeliverForTestAsync();

        var plays = Plays(recorder);
        Assert.Equal(3, plays.Count);
        Assert.Equal("101", plays[0].GetProperty("trackId").GetString());
        Assert.Equal("skip", plays[1].GetProperty("changeReason").GetString());
        Assert.Equal("101", plays[1].GetProperty("trackId").GetString());
        Assert.Equal(plays[0].GetProperty("playId").GetString(), plays[1].GetProperty("playId").GetString());
        Assert.Equal("102", plays[2].GetProperty("trackId").GetString());
        Assert.NotEqual(plays[0].GetProperty("playId").GetString(), plays[2].GetProperty("playId").GetString());

        await FinishAsync(player, run);
    }

    [Fact]
    public async Task Reporter_SendsWaveFeedbackForStartedFinishedAndNextTracks()
    {
        var sockets = PushSocketFactory.Connection(YnisonTestFrames.State(
            paused: false,
            progressMs: 0,
            durationMs: 10_000,
            items:
            [
                new TestItem("101", AlbumId: "100", BatchId: "b1"),
                new TestItem("102", AlbumId: "200", BatchId: "b2"),
            ],
            currentIndex: 0,
            waveSessionId: "sess-1",
            waveSeed: "user:onyourwave",
            playableFrom: ""));
        var handler = new RecordingHandler();
        await using var player = CreatePlayer(new PushSocketFactory(sockets), handler);
        var run = Task.Run(() => player.RunAsync());
        _ = await player.WaitForStateAsync(TimeSpan.FromSeconds(10));
        await YnisonTestWait.UntilAsync(() => handler.Loads.Count == 1);

        var recorder = new ApiRecorder();
        using var http = CreateHttp(recorder);
        using var client = new YandexMusicClient(http, new AuthSession("device-1"));
        using var reporter = CreateReporter(client, player, recorder);
        reporter.Start();
        reporter.PollForTest();
        await reporter.DeliverForTestAsync();

        var started = Plays(recorder)[0];
        Assert.Equal("radio", started.GetProperty("context").GetString());
        Assert.Equal("user:onyourwave", started.GetProperty("contextItem").GetString());
        Assert.Equal("sess-1", started.GetProperty("radioSessionId").GetString());
        Assert.Equal("b1", started.GetProperty("batchId").GetString());
        Assert.True(started.GetProperty("isLivePlayableIndex").GetBoolean());

        var feedback = Feedbacks(recorder, "sess-1");
        Assert.Equal(["radioStarted", "trackStarted"], feedback.Select(item => item.Type));
        Assert.Equal("test-from", feedback[0].From);
        Assert.Equal("b1", feedback[1].BatchId);
        Assert.Equal("101:100", feedback[1].Event.GetProperty("trackId").GetString());

        await player.ReportFinishedAsync();
        await YnisonTestWait.UntilAsync(() => handler.Loads.Count == 2);
        await reporter.DeliverForTestAsync();

        var plays = Plays(recorder);
        Assert.Equal(3, plays.Count);
        Assert.Equal("finish", plays[1].GetProperty("changeReason").GetString());
        Assert.Equal("102", plays[2].GetProperty("trackId").GetString());
        feedback = Feedbacks(recorder, "sess-1");
        Assert.Equal(["radioStarted", "trackStarted", "trackFinished", "trackStarted"], feedback.Select(item => item.Type));
        Assert.Equal("b1", feedback[2].BatchId);
        Assert.Equal("102:200", feedback[3].Event.GetProperty("trackId").GetString());
        Assert.Equal("b2", feedback[3].BatchId);

        await FinishAsync(player, run);
    }

    [Fact]
    public async Task Reporter_DoesNothingWhileThePlayerIsPassive()
    {
        var sockets = PushSocketFactory.Connection(YnisonTestFrames.State(activeDeviceId: "other"));
        var handler = new RecordingHandler();
        await using var player = CreatePlayer(new PushSocketFactory(sockets), handler);
        var run = Task.Run(() => player.RunAsync());
        _ = await player.WaitForStateAsync(TimeSpan.FromSeconds(10));

        var recorder = new ApiRecorder();
        using var http = CreateHttp(recorder);
        using var client = new YandexMusicClient(http, new AuthSession("device-1"));
        using var reporter = CreateReporter(client, player, recorder);
        reporter.Start();
        reporter.PollForTest();
        await reporter.DeliverForTestAsync();

        Assert.Empty(recorder.Requests);
        Assert.Equal(0, reporter.PendingCount);

        await FinishAsync(player, run);
    }

    [Fact]
    public async Task Reporter_RetriesAFailedDelivery()
    {
        var sockets = PushSocketFactory.Connection(YnisonTestFrames.State(
            paused: false,
            progressMs: 0,
            durationMs: 10_000,
            items: [new TestItem("101", AlbumId: "100")],
            currentIndex: 0,
            playableFrom: ""));
        var handler = new RecordingHandler();
        await using var player = CreatePlayer(new PushSocketFactory(sockets), handler);
        var run = Task.Run(() => player.RunAsync());
        _ = await player.WaitForStateAsync(TimeSpan.FromSeconds(10));
        await YnisonTestWait.UntilAsync(() => handler.Loads.Count == 1);

        var recorder = new ApiRecorder { PlayStatus = HttpStatusCode.InternalServerError };
        using var http = CreateHttp(recorder);
        using var client = new YandexMusicClient(http, new AuthSession("device-1"));
        using var reporter = CreateReporter(client, player, recorder);
        reporter.Start();
        reporter.PollForTest();

        await reporter.DeliverForTestAsync();
        Assert.Equal(1, reporter.PendingCount);
        Assert.Single(Plays(recorder));

        recorder.PlayStatus = HttpStatusCode.OK;
        await reporter.DeliverForTestAsync(resetRetry: true);
        Assert.Equal(0, reporter.PendingCount);
        var plays = Plays(recorder);
        Assert.Equal(2, plays.Count);
        Assert.Equal(plays[0].GetProperty("playId").GetString(), plays[1].GetProperty("playId").GetString());

        await FinishAsync(player, run);
    }

    [Fact]
    public async Task Reporter_SavesProgressOnlyForTracksWithRememberPosition()
    {
        var remembered = await RunFinishedSingleTrackAsync("900", rememberPosition: true);
        var save = Assert.Single(remembered.Requests, request => request.Path == "/streams/progress/save-current");
        Assert.Contains("trackId=900", save.Query);
        Assert.Contains("positionSec=10", save.Query);
        Assert.Contains("trackLengthSec=10", save.Query);
        Assert.Contains("finished=true", save.Query);
        Assert.Contains(remembered.Requests, request => request.Path == "/tracks");

        var notRemembered = await RunFinishedSingleTrackAsync("901", rememberPosition: false);
        Assert.DoesNotContain(notRemembered.Requests, request => request.Path == "/streams/progress/save-current");
        Assert.Contains(notRemembered.Requests, request => request.Path == "/tracks");
    }

    [Fact]
    public void Outbox_KeepsNewestProgressAndDropsNonRetryableAndExpiredReports()
    {
        var outbox = new YnisonPlayOutbox();
        var firstProgress = new YnisonProgressDelivery("1", 1, 10, DateTimeOffset.UnixEpoch);
        var secondProgress = new YnisonProgressDelivery("1", 2, 10, DateTimeOffset.UnixEpoch);
        outbox.Extend([firstProgress]);
        outbox.Extend([secondProgress]);
        Assert.Equal(1, outbox.Count);
        Assert.Same(secondProgress, outbox.Peek());

        var deliveries = Enumerable.Range(0, 120)
            .Select(index => new YnisonPlayDeliveryReport(new Play { PlayId = $"p{index}" }))
            .ToList();
        foreach (var delivery in deliveries)
        {
            outbox.Extend([delivery]);
        }

        Assert.Equal(100, outbox.Count);
        Assert.Same(deliveries[20], outbox.Peek());

        outbox.Complete(outbox.Peek()!);
        var retryable = outbox.Peek()!;
        Assert.False(outbox.Fail(retryable, new HttpRequestException("network"), 100.0));
        Assert.False(outbox.Fail(retryable, new HttpRequestException("network"), 399.0));
        Assert.True(outbox.Fail(retryable, new HttpRequestException("network"), 400.0));
        Assert.NotSame(retryable, outbox.Peek());

        var badRequest = new YnisonPlayDeliveryReport(new Play { PlayId = "bad" });
        outbox.Extend([badRequest]);
        var notRetryable = new YandexMusicApiException(HttpStatusCode.BadRequest, null, null);
        Assert.True(outbox.Fail(badRequest, notRetryable, 500.0));
    }

    private static async Task<ApiRecorder> RunFinishedSingleTrackAsync(string trackId, bool rememberPosition)
    {
        var sockets = PushSocketFactory.Connection(YnisonTestFrames.State(
            paused: false,
            progressMs: 0,
            durationMs: 10_000,
            items: [new TestItem(trackId)],
            currentIndex: 0,
            playableFrom: ""));
        var handler = new RecordingHandler();
        await using var player = CreatePlayer(new PushSocketFactory(sockets), handler);
        var run = Task.Run(() => player.RunAsync());
        _ = await player.WaitForStateAsync(TimeSpan.FromSeconds(10));
        await YnisonTestWait.UntilAsync(() => handler.Loads.Count == 1);

        var recorder = new ApiRecorder
        {
            TracksResponse = _ => $$"""
                {"result":[{"id":"{{trackId}}","title":"Podcast","rememberPosition":{{(rememberPosition ? "true" : "false")}}}]}
                """,
        };
        using var http = CreateHttp(recorder);
        using var client = new YandexMusicClient(http, new AuthSession("device-1"));
        using var reporter = CreateReporter(client, player, recorder);
        reporter.Start();
        reporter.PollForTest();
        await reporter.DeliverForTestAsync();
        await player.ReportFinishedAsync();
        await reporter.DeliverForTestAsync();
        await FinishAsync(player, run);
        return recorder;
    }

    private static YnisonPlayer CreatePlayer(PushSocketFactory factory, RecordingHandler handler)
        => new(
            "token-1",
            handler,
            new DeviceProfile("Kitchen", AppName: "test-app", Volume: 0.5),
            "player-1",
            null,
            factory);

    private static HttpClient CreateHttp(ApiRecorder recorder)
        => new(recorder, disposeHandler: false) { BaseAddress = new Uri("https://api.music.yandex.net") };

    private static PlayReporter CreateReporter(YandexMusicClient client, YnisonPlayer player, ApiRecorder recorder)
        => new(
            client,
            player,
            "test-from",
            () => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            () => 0,
            runBackgroundLoop: false);

    private static async Task FinishAsync(YnisonPlayer player, Task run)
    {
        await player.DisposeAsync();
        await run.WaitAsync(TimeSpan.FromSeconds(10));
    }

    private static List<JsonElement> Plays(ApiRecorder recorder)
    {
        var plays = new List<JsonElement>();
        foreach (var request in recorder.Requests.Where(request => request.Path == "/plays"))
        {
            using var document = JsonDocument.Parse(request.Body);
            foreach (var play in document.RootElement.GetProperty("plays").EnumerateArray())
            {
                plays.Add(play.Clone());
            }
        }

        return plays;
    }

    private static List<FeedbackView> Feedbacks(ApiRecorder recorder, string sessionId)
    {
        var feedbacks = new List<FeedbackView>();
        var suffix = $"/rotor/session/{sessionId}/feedback";
        foreach (var request in recorder.Requests.Where(request => request.Path == suffix))
        {
            using var document = JsonDocument.Parse(request.Body);
            var root = document.RootElement;
            feedbacks.Add(new FeedbackView(
                root.GetProperty("event").GetProperty("type").GetString()!,
                root.GetProperty("event").Clone(),
                root.TryGetProperty("from", out var from) ? from.GetString() : null,
                root.TryGetProperty("batchId", out var batchId) ? batchId.GetString() : null));
        }

        return feedbacks;
    }

    private sealed record FeedbackView(string Type, JsonElement Event, string? From, string? BatchId);

    private sealed record ApiRequest(string Path, string Query, string Body);

    private sealed class ApiRecorder : HttpMessageHandler
    {
        private readonly object _lock = new();
        private readonly List<ApiRequest> _requests = [];

        public Func<string, string>? TracksResponse { get; set; }

        public HttpStatusCode PlayStatus { get; set; } = HttpStatusCode.OK;

        public List<ApiRequest> Requests
        {
            get
            {
                lock (_lock)
                {
                    return [.. _requests];
                }
            }
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null
                ? string.Empty
                : await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            var path = request.RequestUri!.AbsolutePath;
            var query = request.RequestUri.Query;
            lock (_lock)
            {
                _requests.Add(new ApiRequest(path, query, body));
            }

            if (path == "/plays")
            {
                if (PlayStatus != HttpStatusCode.OK)
                {
                    return Json(
                        PlayStatus,
                        """{"error":{"name":"internal","message":"failed"}}""");
                }

                return Json(HttpStatusCode.OK, """{"result":"ok"}""");
            }

            if (path.StartsWith("/rotor/session/", StringComparison.Ordinal)
                && path.EndsWith("/feedback", StringComparison.Ordinal))
            {
                return Json(HttpStatusCode.OK, """{"result":{"status":"ok"}}""");
            }

            if (path == "/tracks")
            {
                return Json(HttpStatusCode.OK, TracksResponse?.Invoke(body) ?? """{"result":[]}""");
            }

            if (path == "/streams/progress/save-current")
            {
                return Json(HttpStatusCode.OK, """{"result":"ok"}""");
            }

            return new HttpResponseMessage(HttpStatusCode.NotFound);
        }

        private static HttpResponseMessage Json(HttpStatusCode status, string json)
            => new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
    }
}
