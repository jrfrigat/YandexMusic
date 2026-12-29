using System.Text.Json;
using YandexMusic.Exceptions;
using YandexMusic.Ynison;
using Xunit;

namespace YandexMusic.Tests;

/// <summary>
/// Verifies the Ynison player lifecycle: device registration, handler calls from server state,
/// offline active commands flushed on reconnect, activation, release, disposal and displacement.
/// </summary>
public sealed class YnisonPlayerTests
{
    [Fact]
    public async Task FirstConnect_RegistersPlayableDevice()
    {
        var sockets = PushSocketFactory.Connection(YnisonTestFrames.State(activeDeviceId: "other"));
        var handler = new RecordingHandler();
        await using var player = CreatePlayer(new PushSocketFactory(sockets), handler);
        var run = Task.Run(() => player.RunAsync());
        _ = await player.WaitForStateAsync(TimeSpan.FromSeconds(10));
        await YnisonTestWait.UntilAsync(() => player.PlaybackState is not null);

        using var connect = JsonDocument.Parse(sockets[1].Sent[0]);
        var full = connect.RootElement.GetProperty("update_full_state");
        Assert.False(full.GetProperty("is_currently_active").GetBoolean());
        var device = full.GetProperty("device");
        Assert.Equal("Kitchen", device.GetProperty("info").GetProperty("title").GetString());
        Assert.Equal("test-app", device.GetProperty("info").GetProperty("app_name").GetString());
        Assert.True(device.GetProperty("capabilities").GetProperty("can_be_player").GetBoolean());
        Assert.Equal(100, device.GetProperty("capabilities").GetProperty("volume_granularity").GetInt32());
        Assert.Equal(0.5, device.GetProperty("volume_info").GetProperty("volume").GetDouble(), 3);
        Assert.False(player.IsActive);
        Assert.Empty(handler.Loads);

        await FinishAsync(player, run);
    }

    [Fact]
    public async Task ActiveState_LoadsCurrentItemAndHandlesIncomingChanges()
    {
        var initial = YnisonTestFrames.State(
            paused: false,
            progressMs: 1000,
            durationMs: 10_000,
            playerVolume: 0.5,
            items: [new TestItem("101"), new TestItem("102")],
            currentIndex: 0);
        var sockets = PushSocketFactory.Connection(initial);
        var handler = new RecordingHandler();
        await using var player = CreatePlayer(new PushSocketFactory(sockets), handler);
        var run = Task.Run(() => player.RunAsync());
        _ = await player.WaitForStateAsync(TimeSpan.FromSeconds(10));
        await YnisonTestWait.UntilAsync(() => handler.Loads.Count == 1);
        await YnisonTestWait.UntilAsync(() => Math.Abs(handler.LastVolume - 0.5) < 1e-4);

        Assert.True(player.IsActive);
        Assert.Equal("101", handler.Loads[0].Item.Id);
        Assert.InRange(handler.Loads[0].PositionMs, 1000, 3000);
        Assert.False(handler.Loads[0].Paused);
        Assert.Equal(0.5, handler.LastVolume, 3);

        sockets[1].Push(YnisonTestFrames.State(
            paused: true,
            progressMs: 5000,
            durationMs: 10_000,
            playerVolume: 0.5,
            items: [new TestItem("101"), new TestItem("102")],
            currentIndex: 0));
        await YnisonTestWait.UntilAsync(() => handler.Calls.Contains("pause"));
        Assert.Contains("seek:5000", handler.Calls);

        sockets[1].Push(YnisonTestFrames.State(
            paused: true,
            progressMs: 5000,
            durationMs: 10_000,
            speed: 1.5,
            playerVolume: 0.5,
            items: [new TestItem("101"), new TestItem("102")],
            currentIndex: 0));
        await YnisonTestWait.UntilAsync(() => handler.LastSpeed == 1.5);

        sockets[1].Push(YnisonTestFrames.State(
            paused: true,
            progressMs: 5000,
            durationMs: 10_000,
            speed: 1.5,
            playerVolume: 0.25,
            items: [new TestItem("101"), new TestItem("102")],
            currentIndex: 0));
        await YnisonTestWait.UntilAsync(() => Math.Abs(handler.LastVolume - 0.25) < 1e-4);
        Assert.InRange(player.Volume, 0.2499, 0.2501);

        sockets[1].Push(YnisonTestFrames.State(
            paused: false,
            progressMs: 5000,
            durationMs: 10_000,
            speed: 1.5,
            playerVolume: 0.25,
            items: [new TestItem("101"), new TestItem("102")],
            currentIndex: 0));
        await YnisonTestWait.UntilAsync(() => handler.Calls.Contains("play"));
        Assert.Single(handler.Loads);

        await FinishAsync(player, run);
    }

    [Fact]
    public async Task ActiveCommandWhileOffline_AppliesLocallyAndFlushesFullStateOnReconnect()
    {
        var first = PushSocketFactory.Connection(YnisonTestFrames.State(
            paused: false,
            progressMs: 1000,
            durationMs: 10_000,
            items: [new TestItem("101"), new TestItem("102")],
            currentIndex: 0));
        var second = PushSocketFactory.Connection();
        var sockets = new[] { first[0], first[1], second[0], second[1] };
        var handler = new RecordingHandler();
        await using var player = CreatePlayer(
            new PushSocketFactory(sockets),
            handler,
            new YnisonClientOptions { MaxReconnectAttempts = 5 });
        var run = Task.Run(() => player.RunAsync());
        _ = await player.WaitForStateAsync(TimeSpan.FromSeconds(10));
        await YnisonTestWait.UntilAsync(() => handler.Loads.Count == 1);

        first[1].SendFailure = new IOException("socket dropped");
        await player.PauseAsync();
        await YnisonTestWait.UntilAsync(() => handler.Calls.Contains("pause"));
        Assert.True(player.PlaybackState!.Status.Paused);
        Assert.Single(first[1].Sent);

        first[1].Push("""{"error": {"message": "try again", "details": {"ynison-backoff-millis": "0"}}}""");
        await YnisonTestWait.UntilAsync(() => second[1].Sent.Count > 0, timeoutMs: 10_000);
        using (var connect = JsonDocument.Parse(second[1].Sent[0]))
        {
            var full = connect.RootElement.GetProperty("update_full_state");
            Assert.True(full.GetProperty("is_currently_active").GetBoolean());
            var status = full.GetProperty("player_state").GetProperty("status");
            Assert.True(status.GetProperty("paused").GetBoolean());
            Assert.True(status.GetProperty("progress_ms").GetInt64() >= 1000);
            var playable = full.GetProperty("player_state").GetProperty("player_queue")
                .GetProperty("playable_list")[0];
            Assert.Equal("101", playable.GetProperty("playable_id").GetString());
        }

        await player.ReportPlayingAsync();
        await YnisonTestWait.UntilAsync(() => !player.PlaybackState!.Status.Paused);
        using (var status = JsonDocument.Parse(second[1].Sent[^1]))
        {
            Assert.False(status.RootElement.GetProperty("update_playing_status")
                .GetProperty("playing_status").GetProperty("paused").GetBoolean());
        }

        Assert.DoesNotContain("stop", handler.Calls);
        await FinishAsync(player, run);
    }

    [Fact]
    public async Task Activate_RequestsActivityAndLoadsAfterServerConfirmation()
    {
        var sockets = PushSocketFactory.Connection(YnisonTestFrames.State(
            activeDeviceId: "other",
            paused: false,
            progressMs: 1000,
            durationMs: 10_000));
        var handler = new RecordingHandler();
        await using var player = CreatePlayer(new PushSocketFactory(sockets), handler);
        var run = Task.Run(() => player.RunAsync());
        _ = await player.WaitForStateAsync(TimeSpan.FromSeconds(10));
        await YnisonTestWait.UntilAsync(() => player.PlaybackState is not null);
        Assert.False(player.IsActive);
        Assert.Empty(handler.Loads);

        var activation = player.ActivateAsync();
        await YnisonTestWait.UntilAsync(() => sockets[1].Sent.Any(message =>
            message.Contains("\"update_active_device\"", StringComparison.Ordinal)));
        using (var request = JsonDocument.Parse(sockets[1].Sent[^1]))
        {
            var update = request.RootElement.GetProperty("update_active_device");
            Assert.Equal("player-1", update.GetProperty("device_id_optional").GetString());
        }

        Assert.False(activation.IsCompleted);
        sockets[1].Push(YnisonTestFrames.State(activeDeviceId: "player-1", paused: false, progressMs: 1000));
        await activation.WaitAsync(TimeSpan.FromSeconds(10));
        await YnisonTestWait.UntilAsync(() => handler.Loads.Count == 1);
        Assert.True(player.IsActive);
        Assert.Equal("101", handler.Loads[0].Item.Id);

        await FinishAsync(player, run);
    }

    [Fact]
    public async Task Activate_RaisesTimeoutErrorAndStaysPassiveWhenServerIsSilent()
    {
        var sockets = PushSocketFactory.Connection(YnisonTestFrames.State(activeDeviceId: "other"));
        var handler = new RecordingHandler();
        var errors = new List<Exception>();
        await using var player = CreatePlayer(
            new PushSocketFactory(sockets),
            handler,
            activationTimeout: TimeSpan.FromMilliseconds(150));
        player.Error += (_, error) => errors.Add(error);
        var run = Task.Run(() => player.RunAsync());
        _ = await player.WaitForStateAsync(TimeSpan.FromSeconds(10));
        await YnisonTestWait.UntilAsync(() => player.PlaybackState is not null);

        await player.ActivateAsync().WaitAsync(TimeSpan.FromSeconds(5));

        var timeout = Assert.IsType<YandexMusicYnisonTimeoutException>(Assert.Single(errors));
        Assert.Contains("5 seconds", timeout.Message);
        Assert.False(player.IsActive);
        Assert.Empty(handler.Loads);

        await FinishAsync(player, run);
    }

    [Fact]
    public async Task Release_PausesAndStopsHandlerAfterConfirmation()
    {
        var sockets = PushSocketFactory.Connection(YnisonTestFrames.State(
            activeDeviceId: "player-1",
            paused: false,
            progressMs: 1000));
        var handler = new RecordingHandler();
        await using var player = CreatePlayer(new PushSocketFactory(sockets), handler);
        var run = Task.Run(() => player.RunAsync());
        _ = await player.WaitForStateAsync(TimeSpan.FromSeconds(10));
        await YnisonTestWait.UntilAsync(() => handler.Loads.Count == 1);

        var release = player.ReleaseAsync();
        await YnisonTestWait.UntilAsync(() => sockets[1].Sent.Any(message =>
            message.Contains("\"update_active_device\"", StringComparison.Ordinal)));
        Assert.True(player.PlaybackState!.Status.Paused);
        Assert.Contains("pause", handler.Calls);
        Assert.False(release.IsCompleted);

        sockets[1].Push(YnisonTestFrames.State(activeDeviceId: "", paused: true, progressMs: 1000));
        await release.WaitAsync(TimeSpan.FromSeconds(10));
        await YnisonTestWait.UntilAsync(() => !player.IsActive);
        await YnisonTestWait.UntilAsync(() => handler.Calls.Contains("stop"));
        Assert.Contains("stop", handler.Calls);

        await FinishAsync(player, run);
    }

    [Fact]
    public async Task Dispose_StopsTheActiveHandlerAndEndsTheRun()
    {
        var sockets = PushSocketFactory.Connection(YnisonTestFrames.State(paused: false, progressMs: 1000));
        var handler = new RecordingHandler();
        await using var player = CreatePlayer(new PushSocketFactory(sockets), handler);
        var run = Task.Run(() => player.RunAsync());
        _ = await player.WaitForStateAsync(TimeSpan.FromSeconds(10));
        await YnisonTestWait.UntilAsync(() => handler.Loads.Count == 1);

        await player.DisposeAsync();

        Assert.Contains("stop", handler.Calls);
        Assert.False(player.IsActive);
        await run.WaitAsync(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task DeviceDisplaced_IsTerminalAndStopsTheHandler()
    {
        var sockets = PushSocketFactory.Connection(YnisonTestFrames.State(paused: false, progressMs: 1000));
        var handler = new RecordingHandler();
        await using var player = CreatePlayer(new PushSocketFactory(sockets), handler);
        var run = Task.Run(() => player.RunAsync());
        _ = await player.WaitForStateAsync(TimeSpan.FromSeconds(10));
        await YnisonTestWait.UntilAsync(() => handler.Loads.Count == 1);

        sockets[1].Push("""{"error": {"message": "displaced", "extra_headers": {"ynison-error-code": "400090001"}}}""");
        var failure = await Assert
            .ThrowsAsync<YandexMusicYnisonServerException>(() => run)
            .WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(YnisonServerErrorKind.DeviceDisplaced, failure.Kind);
        Assert.Contains("stop", handler.Calls);
        Assert.False(player.IsActive);
        await player.DisposeAsync();
    }

    [Fact]
    public async Task RemoteOnlyDevice_CannotActivate()
    {
        var sockets = PushSocketFactory.Connection(YnisonTestFrames.State(activeDeviceId: "other"));
        var handler = new RecordingHandler();
        var device = new DeviceProfile("Remote", AppName: "test-app", CanBePlayer: false);
        await using var player = CreatePlayer(new PushSocketFactory(sockets), handler, device: device);
        var run = Task.Run(() => player.RunAsync());
        _ = await player.WaitForStateAsync(TimeSpan.FromSeconds(10));

        await Assert.ThrowsAsync<YandexMusicYnisonUnsupportedException>(() => player.ActivateAsync());

        await FinishAsync(player, run);
    }

    [Fact]
    public async Task RunCancellation_StopsTheActiveHandler()
    {
        var sockets = PushSocketFactory.Connection(YnisonTestFrames.State(paused: false, progressMs: 1000));
        var handler = new RecordingHandler();
        await using var player = CreatePlayer(new PushSocketFactory(sockets), handler);
        using var cts = new CancellationTokenSource();
        var run = Task.Run(() => player.RunAsync(cts.Token));
        _ = await player.WaitForStateAsync(TimeSpan.FromSeconds(10));
        await YnisonTestWait.UntilAsync(() => handler.Loads.Count == 1);

        cts.Cancel();
        await run.WaitAsync(TimeSpan.FromSeconds(10));
        await YnisonTestWait.UntilAsync(() => handler.Calls.Contains("stop"));

        Assert.False(player.IsActive);
        Assert.Equal(ConnectionState.Disconnected, player.ConnectionState);
    }

    [Fact]
    public async Task Unauthorized_IsTerminalAndStopsTheActiveHandler()
    {
        var sockets = PushSocketFactory.Connection(YnisonTestFrames.State(paused: false, progressMs: 1000));
        var handler = new RecordingHandler();
        await using var player = CreatePlayer(new PushSocketFactory(sockets), handler);
        var run = Task.Run(() => player.RunAsync());
        _ = await player.WaitForStateAsync(TimeSpan.FromSeconds(10));
        await YnisonTestWait.UntilAsync(() => handler.Loads.Count == 1);

        sockets[1].Push("""{"error": {"message": "unauthorized", "grpc_code": 16, "http_code": 401}}""");
        var failure = await Assert
            .ThrowsAsync<YandexMusicYnisonServerException>(() => run)
            .WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(YnisonServerErrorKind.Unauthorized, failure.Kind);
        await YnisonTestWait.UntilAsync(() => handler.Calls.Contains("stop"));
        Assert.False(player.IsActive);
    }

    private static YnisonPlayer CreatePlayer(
        PushSocketFactory factory,
        RecordingHandler handler,
        YnisonClientOptions? options = null,
        TimeSpan? activationTimeout = null,
        DeviceProfile? device = null)
        => new(
            "token-1",
            handler,
            device ?? new DeviceProfile("Kitchen", AppName: "test-app", Volume: 0.5),
            "player-1",
            options,
            factory,
            activationTimeout);

    private static async Task FinishAsync(YnisonPlayer player, Task run)
    {
        await player.DisposeAsync();
        await run.WaitAsync(TimeSpan.FromSeconds(10));
    }
}
