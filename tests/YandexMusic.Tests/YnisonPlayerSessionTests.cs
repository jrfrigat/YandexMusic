using System.Text.Json;
using YandexMusic.Ynison;
using Xunit;

namespace YandexMusic.Tests;

/// <summary>
/// Verifies the per-connection session settings of the player and cancellation of background
/// wave continuation requests.
/// </summary>
public sealed class YnisonPlayerSessionTests
{
    [Fact]
    public async Task MuteEventsIfPassive_SendsSessionParamsOnPassiveConnect()
    {
        var sockets = PushSocketFactory.Connection(YnisonTestFrames.State(activeDeviceId: "other"));
        var handler = new RecordingHandler();
        await using var player = CreatePlayer(
            new PushSocketFactory(sockets),
            handler,
            new PlayerSettings(MuteEventsIfPassive: true));
        var run = Task.Run(() => player.RunAsync());
        _ = await player.WaitForStateAsync(TimeSpan.FromSeconds(10));
        await YnisonTestWait.UntilAsync(() => SessionParams(sockets[1].Sent).Count == 1);

        using var document = JsonDocument.Parse(SessionParams(sockets[1].Sent)[0]);
        Assert.True(document.RootElement
            .GetProperty("update_session_params")
            .GetProperty("mute_events_if_passive")
            .GetBoolean());

        await FinishAsync(player, run);
    }

    [Fact]
    public async Task MuteEventsIfPassive_DoesNotSendWhenTheSettingIsOff()
    {
        var sockets = PushSocketFactory.Connection(YnisonTestFrames.State(activeDeviceId: "other"));
        var handler = new RecordingHandler();
        await using var player = CreatePlayer(new PushSocketFactory(sockets), handler, new PlayerSettings());
        var run = Task.Run(() => player.RunAsync());
        _ = await player.WaitForStateAsync(TimeSpan.FromSeconds(10));
        await YnisonTestWait.UntilAsync(() => player.PlaybackState is not null);

        Assert.Empty(SessionParams(sockets[1].Sent));

        await FinishAsync(player, run);
    }

    [Fact]
    public async Task MuteEventsIfPassive_SendsV2SessionParamsOnPassiveConnect()
    {
        var redirect = new PushSocket().Push(YnisonProtocolV2TestData.Redirect);
        var state = new PushSocket().Push(YnisonProtocolV2TestData.FullStateFrame);
        var handler = new RecordingHandler();
        await using var player = new YnisonPlayer(
            "token-1",
            handler,
            new DeviceProfile("Kitchen", AppName: "test-app", Volume: 0.5),
            "me",
            new YnisonClientOptions
            {
                Protocol = YnisonProtocol.V2,
                PlayerSettings = new PlayerSettings(MuteEventsIfPassive: true),
            },
            new PushSocketFactory(redirect, state));
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var run = Task.Run(() => player.RunAsync(cts.Token));
        _ = await player.WaitForStateAsync(TimeSpan.FromSeconds(10));
        await YnisonTestWait.UntilAsync(() =>
            state.Sent.Any(message => message.Contains("\"session_params_command\"", StringComparison.Ordinal)));

        var session = state.Sent.First(message => message.Contains("\"session_params_command\"", StringComparison.Ordinal));
        using var document = JsonDocument.Parse(session);
        var command = document.RootElement.GetProperty("session_params_command");
        Assert.True(command.GetProperty("mute_events_if_passive").GetBoolean());
        Assert.Equal("STANDARD", command.GetProperty("connection_type").GetString());

        await FinishAsync(player, run);
    }

    [Fact]
    public async Task MuteEventsIfPassive_ResendsAfterAnotherDeviceTakesOver()
    {
        var sockets = PushSocketFactory.Connection(YnisonTestFrames.State(
            paused: false,
            progressMs: 1000,
            items: [new TestItem("101")],
            currentIndex: 0));
        var handler = new RecordingHandler();
        await using var player = CreatePlayer(
            new PushSocketFactory(sockets),
            handler,
            new PlayerSettings(MuteEventsIfPassive: true));
        var run = Task.Run(() => player.RunAsync());
        _ = await player.WaitForStateAsync(TimeSpan.FromSeconds(10));
        await YnisonTestWait.UntilAsync(() => handler.Loads.Count == 1);
        var before = SessionParams(sockets[1].Sent).Count;

        sockets[1].Push(YnisonTestFrames.State(
            activeDeviceId: "other",
            paused: true,
            progressMs: 1000,
            items: [new TestItem("101")],
            currentIndex: 0));
        await YnisonTestWait.UntilAsync(() => !player.IsActive);
        await YnisonTestWait.UntilAsync(() => SessionParams(sockets[1].Sent).Count == before + 1);

        using var resend = JsonDocument.Parse(SessionParams(sockets[1].Sent)[^1]);
        Assert.True(resend.RootElement
            .GetProperty("update_session_params")
            .GetProperty("mute_events_if_passive")
            .GetBoolean());
        Assert.Contains("stop", handler.Calls);

        await FinishAsync(player, run);
    }

    [Fact]
    public async Task WaveExtension_CancelsTheProviderRequestOnPause()
    {
        var provider = new BlockingQueueProvider();
        var sockets = PushSocketFactory.Connection(YnisonTestFrames.State(
            paused: false,
            progressMs: 0,
            items: [new TestItem("101")],
            currentIndex: 0,
            waveSessionId: "sess-1",
            recommended: []));
        var handler = new RecordingHandler();
        await using var player = CreatePlayer(
            new PushSocketFactory(sockets),
            handler,
            new PlayerSettings(),
            provider);
        var run = Task.Run(() => player.RunAsync());
        _ = await player.WaitForStateAsync(TimeSpan.FromSeconds(10));
        await YnisonTestWait.UntilAsync(() => handler.Loads.Count == 1);
        await provider.Started.Task.WaitAsync(TimeSpan.FromSeconds(10));

        sockets[1].Push(YnisonTestFrames.State(
            paused: true,
            progressMs: 0,
            items: [new TestItem("101")],
            currentIndex: 0,
            waveSessionId: "sess-1",
            recommended: []));
        await YnisonTestWait.UntilAsync(() => handler.Calls.Contains("pause"));
        await provider.Cancelled.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.True(provider.TokenCancelled);
        if (player.ExtensionTask is { } extension)
        {
            await extension.WaitAsync(TimeSpan.FromSeconds(10));
        }

        await FinishAsync(player, run);
    }

    private static List<string> SessionParams(IEnumerable<string> sent)
        => [.. sent.Where(message => message.Contains("\"update_session_params\"", StringComparison.Ordinal))];

    private static YnisonPlayer CreatePlayer(
        PushSocketFactory factory,
        RecordingHandler handler,
        PlayerSettings settings,
        IYnisonQueueProvider? provider = null)
        => new(
            "token-1",
            handler,
            new DeviceProfile("Kitchen", AppName: "test-app", Volume: 0.5),
            "player-1",
            new YnisonClientOptions { PlayerSettings = settings, QueueProvider = provider },
            factory);

    private static async Task FinishAsync(YnisonPlayer player, Task run)
    {
        await player.DisposeAsync();
        await run.WaitAsync(TimeSpan.FromSeconds(10));
    }

    private sealed class BlockingQueueProvider : IYnisonQueueProvider
    {
        public TaskCompletionSource<bool> Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource<bool> Cancelled { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public bool TokenCancelled { get; private set; }

        public Task<Queue> BuildAsync(Source source, StartOptions options, CancellationToken cancellationToken = default)
            => Task.FromResult(new Queue());

        public async Task<IReadOnlyList<QueueItem>> ExtendAsync(Queue queue, CancellationToken cancellationToken = default)
        {
            _ = Started.TrySetResult(true);
            try
            {
                await Task.Delay(Timeout.Infinite, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                TokenCancelled = cancellationToken.IsCancellationRequested;
                _ = Cancelled.TrySetResult(true);
                throw;
            }

            return [];
        }
    }
}
