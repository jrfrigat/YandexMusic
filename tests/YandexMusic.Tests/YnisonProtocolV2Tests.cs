using System.Text.Json;
using YandexMusic.Exceptions;
using YandexMusic.Tests.Infrastructure;
using YandexMusic.Ynison;
using Xunit;

namespace YandexMusic.Tests;

/// <summary>
/// Verifies Ynison protocol v2 selection, the connect handshake, state decoding, partial updates,
/// unknown-value tolerance and the v2-specific public API behaviour.
/// </summary>
public sealed class YnisonProtocolV2Tests
{
    [Fact]
    public void DefaultOptions_UseV1()
    {
        var options = new YnisonClientOptions();

        Assert.Equal(YnisonProtocol.V1, options.Protocol);
    }

    [Fact]
    public async Task V2Capabilities_ExcludePlayQueueAndIncludeV2OnlyActions()
    {
        await using var client = new YnisonClient(
            "token-1",
            "device-x",
            new YnisonClientOptions { Protocol = YnisonProtocol.V2 });

        Assert.DoesNotContain(Capability.PlayQueue, client.Capabilities);
        Assert.Contains(Capability.Playback, client.Capabilities);
        Assert.Contains(Capability.StartSource, client.Capabilities);
        Assert.Contains(Capability.PrivateGroup, client.Capabilities);
        Assert.Contains(Capability.Spectator, client.Capabilities);
    }

    [Fact]
    public async Task V2Handshake_ConnectsToV2ServiceConnectsAndDecodesFullState()
    {
        const string stateFrame = YnisonProtocolV2TestData.FullStateFrame;
        var redirectSocket = new FakeSocket([YnisonProtocolV2TestData.Redirect]);
        var stateSocket = new FakeSocket([stateFrame]);
        var factory = new FakeSocketFactory([redirectSocket, stateSocket]);
        await using var client = new YnisonClient(
            "token-1",
            "device-x",
            new YnisonClientOptions { Protocol = YnisonProtocol.V2 },
            factory);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var stateEvents = 0;
        client.StateReceived += (_, _) => Interlocked.Increment(ref stateEvents);
        var run = Task.Run(() => client.RunAsync(cts.Token));

        var frame = await client.WaitForStateAsync(TimeSpan.FromSeconds(10));

        Assert.NotNull(frame);
        Assert.Null(client.LatestState);
        Assert.Equal(0, Volatile.Read(ref stateEvents));
        Assert.Equal(
            "wss://ynison-fallback.music.yandex.ru/ynison_state.v2.YnisonStateService/PutYnisonState",
            stateSocket.Uri!.ToString());
        var request = Assert.Single(stateSocket.Sent);
        using var document = JsonDocument.Parse(request);
        var root = document.RootElement;
        Assert.False(string.IsNullOrEmpty(root.GetProperty("rid").GetString()));
        Assert.Equal("DO_NOT_INTERCEPT_BY_DEFAULT", root.GetProperty("activity_interception_type").GetString());
        Assert.Equal("0.0.1", root.GetProperty("target_api_version").GetProperty("version").GetString());
        var connect = root.GetProperty("connect_command");
        var device = connect.GetProperty("device_snapshot");
        Assert.Equal("device-x", device.GetProperty("info").GetProperty("device_id").GetString());
        Assert.Equal("WEB", device.GetProperty("info").GetProperty("type").GetString());
        Assert.Equal("STANDARD", device.GetProperty("connection_type").GetString());
        Assert.False(device.GetProperty("is_currently_active").GetBoolean());
        Assert.False(device.GetProperty("capabilities").GetProperty("can_be_player").GetBoolean());
        Assert.True(device.GetProperty("capabilities").GetProperty("can_be_remote_controller").GetBoolean());
        Assert.Equal(0.0, device.GetProperty("volume_info").GetProperty("volume").GetDouble());
        var snapshot = connect.GetProperty("player_state_snapshot");
        Assert.True(snapshot.GetProperty("state").GetProperty("queue").TryGetProperty("empty_queue", out _));
        Assert.Equal("0", snapshot.GetProperty("version").GetProperty("action_timestamp_ms").GetString());
        Assert.False(string.IsNullOrEmpty(snapshot.GetProperty("version").GetProperty("revision").GetString()));

        var playback = client.PlaybackState;
        Assert.NotNull(playback);
        Assert.Equal(ConnectionState.Passive, client.ConnectionState);
        Assert.Equal(QueueType.Tracks, playback.Queue.Type);
        Assert.Equal(3, playback.Queue.Items.Count);
        Assert.Equal(1, playback.Queue.CurrentIndex);
        Assert.Equal(3, playback.Queue.LiveIndex);
        Assert.Equal(RepeatMode.All, playback.Queue.RepeatMode);
        Assert.Equal([1, 0, 2], playback.Queue.Shuffle!);
        Assert.Equal("rev-1", playback.Queue.Version.Id);
        Assert.Equal(SourceType.Wave, playback.Queue.Source!.Type);
        Assert.Equal(["user:onyourwave"], playback.Queue.Source.Seeds);
        Assert.Null(playback.Queue.Wave);
        Assert.Equal("1001", playback.CurrentItem!.Id);
        Assert.Equal("a1", playback.CurrentItem.AlbumId);
        Assert.Equal("b1", playback.CurrentItem.BatchId);
        Assert.Equal("Second", playback.CurrentItem.Title);
        Assert.Equal("cover-1", playback.CurrentItem.CoverUrl);
        Assert.Equal("wave", playback.CurrentItem.Analytics.From);
        Assert.Equal(SourceType.Wave, playback.CurrentItem.Source!.Type);
        Assert.Equal(200_000, playback.Status.DurationMs);
        Assert.True(playback.Status.Paused);
        Assert.Equal(1000, playback.Status.PositionMs);
        Assert.Equal("rev-1", playback.Status.Version.Id);
        var active = Assert.Single(playback.Devices);
        Assert.Equal("device-a", active.Id);
        Assert.Equal(DeviceType.Web, active.Type);
        Assert.Equal(0.6, active.Volume, precision: 5);
        Assert.True(active.CanBeVolumeControlled);
        Assert.Equal("device-a", playback.ActiveDeviceId);
        Assert.Equal("device-a", client.ActiveDevice!.Id);
        Assert.Equal("1001", client.CurrentItem!.Id);

        await client.DisposeAsync();
        await run.WaitAsync(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task V2WaitForState_ReturnsSynthesizedEmptyFrame()
    {
        var factory = new FakeSocketFactory(
        [
            new FakeSocket([YnisonProtocolV2TestData.Redirect]),
            new FakeSocket([YnisonProtocolV2TestData.FullStateFrame]),
        ]);
        await using var client = new YnisonClient(
            "token-1",
            "device-x",
            new YnisonClientOptions { Protocol = YnisonProtocol.V2 },
            factory);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var run = Task.Run(() => client.RunAsync(cts.Token));

        var frame = await client.WaitForStateAsync(TimeSpan.FromSeconds(10));

        Assert.NotNull(client.PlaybackState);
        Assert.Null(frame.PlayerState);
        Assert.Null(client.LatestState);
        await client.DisposeAsync();
        await run.WaitAsync(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task V2UpdateToken_UsesCurrentTokenForNextConnection()
    {
        var redirectSocket = new FakeSocket([YnisonProtocolV2TestData.Redirect]);
        var stateSocket = new FakeSocket([YnisonProtocolV2TestData.FullStateFrame]);
        var factory = new FakeSocketFactory([redirectSocket, stateSocket]);
        await using var client = new YnisonClient(
            "old-token",
            "device-x",
            new YnisonClientOptions { Protocol = YnisonProtocol.V2 },
            factory);
        client.UpdateToken("new-token");
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var run = Task.Run(() => client.RunAsync(cts.Token));

        _ = await client.WaitForStateAsync(TimeSpan.FromSeconds(10));

        Assert.Equal("OAuth new-token", redirectSocket.Headers!["Authorization"]);
        Assert.Equal("OAuth new-token", stateSocket.Headers!["Authorization"]);
        await client.DisposeAsync();
        await run.WaitAsync(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task V2MalformedFrame_IsReportedAndSkipped()
    {
        var factory = new FakeSocketFactory(
        [
            new FakeSocket([YnisonProtocolV2TestData.Redirect]),
            new FakeSocket(
            [
                """{"full_state":"fake"}""",
                YnisonProtocolV2TestData.FullStateFrame,
            ]),
        ]);
        await using var client = new YnisonClient(
            "token-1",
            "device-x",
            new YnisonClientOptions { Protocol = YnisonProtocol.V2 },
            factory);
        var errors = new List<Exception>();
        client.Error += (_, error) => errors.Add(error);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var run = Task.Run(() => client.RunAsync(cts.Token));

        _ = await client.WaitForStateAsync(TimeSpan.FromSeconds(10));

        Assert.NotNull(client.PlaybackState);
        Assert.Contains(errors, error => error is YandexMusicYnisonException);
        await client.DisposeAsync();
        await run.WaitAsync(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task V2UnknownQueueEnumAndEvent_AreTolerated()
    {
        const string unknownQueueFrame =
            """
            {"full_state":{"player_state":{
              "state":{
                "playing_status":{"progress_ms":"5","duration_ms":"10","paused":true,"playback_speed":1.0},
                "queue":{"podcast_queue":{"id":"fake"},"analytics_context":{"from":"fake-from"}},
                "options":{"repeat_mode":"FUTURE","shuffle":{"playable_indices":[1,0]}},
                "fallback_meta":{"title":"Fake","cover_url":"fake-cover"}
              },
              "version":{"revision":"rev-u","action_timestamp_ms":"0"}},
              "devices":[{"info":{"device_id":"fake","type":"FUTURE"}}],
              "active_device_id":"fake"}}
            """;
        var factory = new FakeSocketFactory(
        [
            new FakeSocket([YnisonProtocolV2TestData.Redirect]),
            new FakeSocket([unknownQueueFrame, """{"future":{}}"""]),
        ]);
        await using var client = new YnisonClient(
            "token-1",
            "device-x",
            new YnisonClientOptions { Protocol = YnisonProtocol.V2 },
            factory);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var run = Task.Run(() => client.RunAsync(cts.Token));

        _ = await client.WaitForStateAsync(TimeSpan.FromSeconds(10));

        var playback = client.PlaybackState!;
        Assert.Equal(QueueType.Unknown, playback.Queue.Type);
        Assert.Equal(RepeatMode.None, playback.Queue.RepeatMode);
        Assert.Null(playback.Queue.Shuffle);
        Assert.Equal(DeviceType.Unspecified, playback.Devices[0].Type);
        await client.DisposeAsync();
        await run.WaitAsync(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task V2PartialStateUpdates_UpdateStatusOptionsAndDevices()
    {
        var factory = new FakeSocketFactory(
        [
            new FakeSocket([YnisonProtocolV2TestData.Redirect]),
            new FakeSocket(
            [
                YnisonProtocolV2TestData.FullStateFrame,
                YnisonProtocolV2TestData.UpdateStatusFrame(paused: false),
                YnisonProtocolV2TestData.UpdateOptionsFrame("REPEAT_MODE_ONE"),
                YnisonProtocolV2TestData.DeviceStatesUpdateFrame(),
            ]),
        ]);
        await using var client = new YnisonClient(
            "token-1",
            "device-x",
            new YnisonClientOptions { Protocol = YnisonProtocol.V2 },
            factory);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var run = Task.Run(() => client.RunAsync(cts.Token));

        _ = await client.WaitForStateAsync(TimeSpan.FromSeconds(10));
        await YnisonTestWait.UntilAsync(() =>
            client.PlaybackState is { } state
            && !state.Status.Paused
            && state.Queue.RepeatMode == RepeatMode.One
            && state.Devices.Count == 2);

        var playback = client.PlaybackState!;
        Assert.Equal(5000, playback.Status.PositionMs);
        Assert.Equal(RepeatMode.One, playback.Queue.RepeatMode);
        Assert.Equal([2, 1, 0], playback.Queue.Shuffle!);
        Assert.Equal("rev-3", playback.Queue.Version.Id);
        Assert.Equal("device-b", playback.Devices[1].Id);
        Assert.Equal(DeviceType.Android, playback.Devices[1].Type);
        Assert.True(playback.Devices[1].IsOffline);
        Assert.Equal(0.25, playback.Devices[1].Volume, precision: 5);
        await client.DisposeAsync();
        await run.WaitAsync(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task V2SendAsync_ThrowsUnsupported()
    {
        var factory = new FakeSocketFactory(
        [
            new FakeSocket([YnisonProtocolV2TestData.Redirect]),
            new FakeSocket([YnisonProtocolV2TestData.FullStateFrame]),
        ]);
        await using var client = new YnisonClient(
            "token-1",
            "device-x",
            new YnisonClientOptions { Protocol = YnisonProtocol.V2 },
            factory);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var run = Task.Run(() => client.RunAsync(cts.Token));
        _ = await client.WaitForStateAsync(TimeSpan.FromSeconds(10));

        await Assert.ThrowsAsync<YandexMusicYnisonUnsupportedException>(
            () => client.SendAsync(YnisonRequests.CreateUpdateFullStateRequest("device-x")));

        await client.DisposeAsync();
        await run.WaitAsync(TimeSpan.FromSeconds(10));
    }
}
