using System.Text.Json;
using YandexMusic.Exceptions;
using YandexMusic.Ynison;
using Xunit;

namespace YandexMusic.Tests;

/// <summary>Verifies basic YnisonPlayer compatibility with protocol v2.</summary>
public sealed class YnisonProtocolV2PlayerTests
{
    [Fact]
    public async Task PlayerV2_ConnectsLoadsActiveStateAndReportsPause()
    {
        var redirect = new PushSocket().Push(YnisonProtocolV2TestData.Redirect);
        var state = new PushSocket().Push(YnisonProtocolV2TestData.ActivePlayerStateFrame);
        var factory = new PushSocketFactory(redirect, state);
        var handler = new RecordingHandler();
        await using var player = CreatePlayer(factory, handler);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var run = Task.Run(() => player.RunAsync(cts.Token));

        _ = await player.WaitForStateAsync(TimeSpan.FromSeconds(10));
        await YnisonTestWait.UntilAsync(() => handler.Loads.Count == 1);

        Assert.Null(player.LatestState);
        Assert.True(player.IsActive);
        Assert.Equal(ConnectionState.Active, player.ConnectionState);
        Assert.Equal("101", handler.Loads[0].Item.Id);
        using (var connect = JsonDocument.Parse(state.Sent[0]))
        {
            var snapshot = connect.RootElement.GetProperty("connect_command").GetProperty("device_snapshot");
            Assert.Equal("me", snapshot.GetProperty("info").GetProperty("device_id").GetString());
            Assert.Equal("Kitchen", snapshot.GetProperty("info").GetProperty("title").GetString());
            Assert.True(snapshot.GetProperty("capabilities").GetProperty("can_be_player").GetBoolean());
            Assert.Equal(0.5, snapshot.GetProperty("volume_info").GetProperty("volume").GetDouble(), precision: 5);
            Assert.Equal("STANDARD", snapshot.GetProperty("connection_type").GetString());
        }

        await player.PauseAsync();
        await YnisonTestWait.UntilAsync(() => handler.Calls.Contains("pause"));

        using (var report = JsonDocument.Parse(state.Sent[^1]))
        {
            var command = report.RootElement.GetProperty("player_state_command");
            var status = command.GetProperty("update_playing_status");
            Assert.True(status.GetProperty("paused").GetBoolean());
            Assert.False(string.IsNullOrEmpty(command.GetProperty("version").GetProperty("revision").GetString()));
        }

        await player.DisposeAsync();
        await run.WaitAsync(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task PlayerV2_AppliesForwardedCommandAndReportsState()
    {
        var redirect = new PushSocket().Push(YnisonProtocolV2TestData.Redirect);
        var state = new PushSocket().Push(YnisonProtocolV2TestData.ActivePlayerStateFrame);
        var factory = new PushSocketFactory(redirect, state);
        var handler = new RecordingHandler();
        await using var player = CreatePlayer(factory, handler);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var run = Task.Run(() => player.RunAsync(cts.Token));
        _ = await player.WaitForStateAsync(TimeSpan.FromSeconds(10));
        await YnisonTestWait.UntilAsync(() => handler.Loads.Count == 1);

        state.Push(
            """{"forwarded_player_command":{"play_item":{"index":1},"expected_revision":"rev-1"},"rid":"cmd-1"}""");
        await YnisonTestWait.UntilAsync(() =>
            handler.Loads.Count == 2
            && player.PlaybackState!.Queue.CurrentIndex == 1
            && state.Sent.Count >= 2);
        Assert.Equal("102", handler.Loads[1].Item.Id);
        using (var report = JsonDocument.Parse(state.Sent[^1]))
        {
            Assert.True(
                report.RootElement.GetProperty("player_state_command").TryGetProperty("update_state", out _));
        }

        state.Push(
            """{"forwarded_player_command":{"remove_from_queue":{"indices":[0]},"expected_revision":"rev-1"},"rid":"cmd-2"}""");
        await YnisonTestWait.UntilAsync(() => player.PlaybackState!.Queue.Items.Count == 1 && state.Sent.Count >= 3);

        var errors = new List<Exception>();
        player.Error += (_, error) => errors.Add(error);
        state.Push(
            """{"forwarded_player_command":{"play_item":{"index":0},"expected_revision":"rev-1"},"rid":"cmd-3"}""");
        await YnisonTestWait.UntilAsync(() => errors.Count == 1);
        Assert.IsType<YandexMusicYnisonConflictException>(errors[0]);
        Assert.Single(player.PlaybackState!.Queue.Items);

        await player.DisposeAsync();
        await run.WaitAsync(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task PlayerV2_AutoDoesNotFallBackForSpectator()
    {
        var redirect = new PushSocket().Push(YnisonProtocolV2TestData.Redirect);
        var state = new PushSocket().Push(YnisonProtocolV2TestData.UnsupportedProtocolFrame);
        var factory = new PushSocketFactory(redirect, state);
        var handler = new RecordingHandler();
        await using var player = CreatePlayer(
            factory,
            handler,
            new DeviceProfile("Kitchen", AppName: "test-app", Volume: 0.5, ConnectionType: ConnectionType.Spectator),
            new YnisonClientOptions { Protocol = YnisonProtocol.Auto });

        var failure = await Assert.ThrowsAsync<YandexMusicYnisonProtocolException>(
                () => player.RunAsync(CancellationToken.None))
            .WaitAsync(TimeSpan.FromSeconds(10));

        Assert.NotNull(failure);
    }

    private static YnisonPlayer CreatePlayer(
        PushSocketFactory factory,
        RecordingHandler handler,
        DeviceProfile? device = null,
        YnisonClientOptions? options = null)
        => new(
            "token-1",
            handler,
            device ?? new DeviceProfile("Kitchen", AppName: "test-app", Volume: 0.5),
            "me",
            options ?? new YnisonClientOptions { Protocol = YnisonProtocol.V2 },
            factory);
}
