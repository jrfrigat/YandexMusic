using System.Collections.Concurrent;
using System.Text.Json;
using YandexMusic.Exceptions;
using YandexMusic.Ynison;
using Xunit;

namespace YandexMusic.Tests;

/// <summary>
/// Verifies playback selection and reporting on the Ynison player: natural finish, repeat,
/// wave continuation, load errors, progress measurements, volume and track info.
/// </summary>
public sealed class YnisonPlayerPlaybackTests
{
    [Fact]
    public async Task ReportFinished_AdvancesAndWrapsWithRepeatAll()
    {
        var sockets = PushSocketFactory.Connection(YnisonTestFrames.State(
            paused: false,
            progressMs: 9000,
            items: [new TestItem("101"), new TestItem("102")],
            currentIndex: 0));
        var handler = new RecordingHandler();
        await using var player = CreatePlayer(new PushSocketFactory(sockets), handler);
        var run = Task.Run(() => player.RunAsync());
        _ = await player.WaitForStateAsync(TimeSpan.FromSeconds(10));
        await YnisonTestWait.UntilAsync(() => handler.Loads.Count == 1);

        await player.ReportFinishedAsync();
        await YnisonTestWait.UntilAsync(() => handler.Loads.Count == 2);

        Assert.Equal("102", player.PlaybackState!.CurrentItem!.Id);
        Assert.Equal("102", handler.Loads[1].Item.Id);
        Assert.Equal(0, handler.Loads[1].PositionMs);
        Assert.False(handler.Loads[1].Paused);
        using (var request = JsonDocument.Parse(sockets[1].Sent[^1]))
        {
            var queue = request.RootElement.GetProperty("update_player_state")
                .GetProperty("player_state").GetProperty("player_queue");
            Assert.Equal(1, queue.GetProperty("current_playable_index").GetInt32());
        }

        await FinishAsync(player, run);

        var wrapSockets = PushSocketFactory.Connection(YnisonTestFrames.State(
            paused: false,
            progressMs: 9000,
            repeatMode: "ALL",
            items: [new TestItem("101"), new TestItem("102"), new TestItem("103")],
            currentIndex: 2));
        var wrapHandler = new RecordingHandler();
        await using var wrapPlayer = CreatePlayer(new PushSocketFactory(wrapSockets), wrapHandler);
        var wrapRun = Task.Run(() => wrapPlayer.RunAsync());
        _ = await wrapPlayer.WaitForStateAsync(TimeSpan.FromSeconds(10));
        await YnisonTestWait.UntilAsync(() => wrapHandler.Loads.Count == 1);

        await wrapPlayer.ReportFinishedAsync();
        await YnisonTestWait.UntilAsync(() => wrapHandler.Loads.Count == 2);

        Assert.Equal("101", wrapPlayer.PlaybackState!.CurrentItem!.Id);
        Assert.Equal(0, wrapPlayer.PlaybackState.Queue.CurrentIndex);
        await FinishAsync(wrapPlayer, wrapRun);
    }

    [Fact]
    public async Task ReportFinished_RepeatOneReloadsTheSameItem()
    {
        var sockets = PushSocketFactory.Connection(YnisonTestFrames.State(
            paused: false,
            progressMs: 9000,
            repeatMode: "ONE",
            items: [new TestItem("101")],
            currentIndex: 0));
        var handler = new RecordingHandler();
        await using var player = CreatePlayer(new PushSocketFactory(sockets), handler);
        var run = Task.Run(() => player.RunAsync());
        _ = await player.WaitForStateAsync(TimeSpan.FromSeconds(10));
        await YnisonTestWait.UntilAsync(() => handler.Loads.Count == 1);

        await player.ReportFinishedAsync();
        await YnisonTestWait.UntilAsync(() => handler.Loads.Count == 2);

        Assert.Equal(["101", "101"], handler.Loads.Select(load => load.Item.Id));
        Assert.Equal(0, handler.Loads[1].PositionMs);
        Assert.False(handler.Loads[1].Paused);
        Assert.Equal("101", player.PlaybackState!.CurrentItem!.Id);
        Assert.False(player.PlaybackState.Status.Paused);

        await FinishAsync(player, run);
    }

    [Fact]
    public async Task ReportFinished_TakesWaveRecommendation()
    {
        var sockets = PushSocketFactory.Connection(YnisonTestFrames.State(
            paused: false,
            progressMs: 9000,
            items: [new TestItem("101")],
            currentIndex: 0,
            waveSessionId: "sess-1",
            recommended: [new TestItem("202", AlbumId: "300", BatchId: "b2")]));
        var handler = new RecordingHandler();
        await using var player = CreatePlayer(new PushSocketFactory(sockets), handler);
        var run = Task.Run(() => player.RunAsync());
        _ = await player.WaitForStateAsync(TimeSpan.FromSeconds(10));
        await YnisonTestWait.UntilAsync(() => handler.Loads.Count == 1);

        await player.ReportFinishedAsync();
        await YnisonTestWait.UntilAsync(() => handler.Loads.Count == 2);

        Assert.Equal("202", player.PlaybackState!.CurrentItem!.Id);
        Assert.Equal("202", handler.Loads[1].Item.Id);
        Assert.Equal("b2", handler.Loads[1].Item.BatchId);

        await FinishAsync(player, run);
    }

    [Fact]
    public async Task ReportFinished_ExtendsWaveWhenRecommendationsRunOut()
    {
        var recommendation = new QueueItem { Id = "303", AlbumId = "300", Title = "Extended" };
        var sockets = PushSocketFactory.Connection(YnisonTestFrames.State(
            paused: false,
            progressMs: 9000,
            items: [new TestItem("101")],
            currentIndex: 0,
            waveSessionId: "sess-1",
            recommended: []));
        var handler = new RecordingHandler();
        await using var player = CreatePlayer(
            new PushSocketFactory(sockets),
            handler,
            new YnisonClientOptions { QueueProvider = new TestQueueProvider(recommendation) });
        var run = Task.Run(() => player.RunAsync());
        _ = await player.WaitForStateAsync(TimeSpan.FromSeconds(10));
        await YnisonTestWait.UntilAsync(() => handler.Loads.Count == 1);

        await YnisonTestWait.UntilAsync(() => player.ExtensionTask is not null);
        await player.ExtensionTask!.WaitAsync(TimeSpan.FromSeconds(10));
        await YnisonTestWait.UntilAsync(() => player.PlaybackState!.Queue.Wave?.Recommended.Count == 1);
        Assert.Equal("303", player.PlaybackState!.Queue.Wave!.Recommended[0].Id);

        await player.ReportFinishedAsync();
        await YnisonTestWait.UntilAsync(() => handler.Loads.Count == 2);
        Assert.Equal("303", player.PlaybackState!.CurrentItem!.Id);
        Assert.Equal("303", handler.Loads[1].Item.Id);

        await FinishAsync(player, run);
    }

    [Fact]
    public async Task LoadError_SkipsTheItemAndConsecutiveErrorsStopPlayback()
    {
        var sockets = PushSocketFactory.Connection(YnisonTestFrames.State(
            paused: false,
            progressMs: 0,
            items: [new TestItem("101"), new TestItem("102")],
            currentIndex: 0));
        var handler = new RecordingHandler();
        handler.FailLoadIds.Add("101");
        var errors = new ConcurrentBag<Exception>();
        await using var player = CreatePlayer(new PushSocketFactory(sockets), handler);
        player.Error += (_, error) => errors.Add(error);
        var run = Task.Run(() => player.RunAsync());
        _ = await player.WaitForStateAsync(TimeSpan.FromSeconds(10));

        await YnisonTestWait.UntilAsync(() => handler.Loads.Count == 2);
        Assert.Contains("101", Assert.IsType<YandexMusicYnisonException>(Assert.Single(errors)).Message);
        Assert.Equal(["101", "102"], handler.Loads.Select(load => load.Item.Id));
        Assert.Equal("102", player.PlaybackState!.CurrentItem!.Id);
        Assert.DoesNotContain("stop", handler.Calls);
        await FinishAsync(player, run);

        var stopSockets = PushSocketFactory.Connection(YnisonTestFrames.State(
            paused: false,
            progressMs: 0,
            items: [new TestItem("101"), new TestItem("102"), new TestItem("103")],
            currentIndex: 0));
        var stopHandler = new RecordingHandler();
        var stopErrors = new ConcurrentBag<Exception>();
        await using var stopPlayer = CreatePlayer(
            new PushSocketFactory(stopSockets),
            stopHandler,
            new YnisonClientOptions { PlayerSettings = new PlayerSettings(MaxConsecutiveErrors: 1) });
        stopPlayer.Error += (_, error) => stopErrors.Add(error);
        var stopRun = Task.Run(() => stopPlayer.RunAsync());
        _ = await stopPlayer.WaitForStateAsync(TimeSpan.FromSeconds(10));
        await YnisonTestWait.UntilAsync(() => stopHandler.Loads.Count == 1);

        await stopPlayer.ReportErrorAsync(stopHandler.Loads[0].Item, new InvalidOperationException("first"));
        await YnisonTestWait.UntilAsync(() => stopHandler.Loads.Count == 2);
        Assert.Equal("102", stopPlayer.PlaybackState!.CurrentItem!.Id);

        await stopPlayer.ReportErrorAsync(stopHandler.Loads[1].Item, new InvalidOperationException("second"));
        await YnisonTestWait.UntilAsync(() => stopHandler.Calls.Contains("stop"));
        Assert.Equal(2, stopErrors.Count);
        Assert.Equal(2, stopHandler.Loads.Count);
        Assert.Equal("102", stopPlayer.PlaybackState!.CurrentItem!.Id);
        Assert.True(stopPlayer.PlaybackState.Status.Paused);

        await FinishAsync(stopPlayer, stopRun);
    }

    [Fact]
    public async Task ReportProgress_UpdatesStateSilentlyAndSendsOnlyOnDrift()
    {
        var sockets = PushSocketFactory.Connection(YnisonTestFrames.State(
            paused: false,
            progressMs: 0,
            durationMs: 10_000));
        var handler = new RecordingHandler();
        var measured = new List<PlaybackMeasuredEventArgs>();
        await using var player = CreatePlayer(new PushSocketFactory(sockets), handler);
        player.Measured += (_, args) => measured.Add(args);
        var run = Task.Run(() => player.RunAsync());
        _ = await player.WaitForStateAsync(TimeSpan.FromSeconds(10));
        await YnisonTestWait.UntilAsync(() => handler.Loads.Count == 1);

        var sentBefore = sockets[1].Sent.Count;
        await player.ReportProgressAsync(1000, 10_000);
        Assert.InRange(player.PlaybackState!.Status.GetPositionMs(), 1000, 1500);
        Assert.Equal(sentBefore, sockets[1].Sent.Count);
        Assert.Single(measured);
        Assert.Equal(0, measured[0].Previous.Status.PositionMs);

        await player.ReportProgressAsync(8000, 10_000);
        Assert.InRange(player.PlaybackState.Status.GetPositionMs(), 8000, 8500);
        Assert.Equal(sentBefore + 1, sockets[1].Sent.Count);
        Assert.Equal(2, measured.Count);
        using (var status = JsonDocument.Parse(sockets[1].Sent[^1]))
        {
            var raw = status.RootElement.GetProperty("update_playing_status").GetProperty("playing_status");
            Assert.Equal(8000, raw.GetProperty("progress_ms").GetInt64());
        }

        await player.ReportPausedAsync();
        Assert.True(player.PlaybackState.Status.Paused);
        await player.ReportPlayingAsync();
        Assert.False(player.PlaybackState.Status.Paused);

        await FinishAsync(player, run);
    }

    [Fact]
    public async Task ReportVolumeAndTrackInfo_UpdateLocalStateAndSendRequests()
    {
        var sockets = PushSocketFactory.Connection(YnisonTestFrames.State(
            paused: false,
            progressMs: 0,
            playerVolume: 0.5,
            items: [new TestItem("101", Title: "")],
            currentIndex: 0));
        var handler = new RecordingHandler();
        await using var player = CreatePlayer(new PushSocketFactory(sockets), handler);
        var run = Task.Run(() => player.RunAsync());
        _ = await player.WaitForStateAsync(TimeSpan.FromSeconds(10));
        await YnisonTestWait.UntilAsync(() => handler.Loads.Count == 1);

        await player.ReportVolumeAsync(0.3);
        Assert.Equal(0.3, player.Volume, 3);
        Assert.Equal(0.3, handler.LastVolume, 3);
        Assert.Equal(0.3, player.PlaybackState!.GetDevice("player-1")!.Volume, 3);
        using (var volume = JsonDocument.Parse(sockets[1].Sent[^1]))
        {
            var update = volume.RootElement.GetProperty("update_volume_info");
            Assert.Equal("player-1", update.GetProperty("device_id").GetString());
            Assert.Equal(0.3, update.GetProperty("volume_info").GetProperty("volume").GetDouble(), 3);
        }

        await player.ReportTrackInfoAsync(handler.Loads[0].Item, "Filled", "cover");
        Assert.Equal("Filled", player.PlaybackState!.CurrentItem!.Title);
        Assert.Equal("cover", player.PlaybackState.CurrentItem.CoverUrl);
        using (var info = JsonDocument.Parse(sockets[1].Sent[^1]))
        {
            var playable = info.RootElement.GetProperty("update_player_state")
                .GetProperty("player_state").GetProperty("player_queue")
                .GetProperty("playable_list")[0];
            Assert.Equal("Filled", playable.GetProperty("title").GetString());
            Assert.Equal("cover", playable.GetProperty("cover_url_optional").GetString());
        }

        await FinishAsync(player, run);
    }

    private static YnisonPlayer CreatePlayer(
        PushSocketFactory factory,
        RecordingHandler handler,
        YnisonClientOptions? options = null)
        => new(
            "token-1",
            handler,
            new DeviceProfile("Kitchen", AppName: "test-app", Volume: 0.5),
            "player-1",
            options,
            factory);

    private static async Task FinishAsync(YnisonPlayer player, Task run)
    {
        await player.DisposeAsync();
        await run.WaitAsync(TimeSpan.FromSeconds(10));
    }

    private sealed class TestQueueProvider : IYnisonQueueProvider
    {
        private readonly QueueItem[] _recommendations;

        public TestQueueProvider(params QueueItem[] recommendations)
        {
            _recommendations = recommendations;
        }

        public Task<Queue> BuildAsync(Source source, StartOptions options, CancellationToken cancellationToken = default)
            => Task.FromResult(new Queue());

        public Task<IReadOnlyList<QueueItem>> ExtendAsync(Queue queue, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<QueueItem>>(_recommendations);
    }
}
