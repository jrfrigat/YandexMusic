using Spectre.Console;
using Spectre.Console.Rendering;
using YandexMusic;
using YandexMusic.Exceptions;
using YandexMusic.Ynison;
using YandexMusicTerminal.Auth;
using YandexMusicTerminal.Catalog;
using YandexMusicTerminal.Diagnostics;
using YandexMusicTerminal.Playback;
using YandexMusicTerminal.Ui;
using YnisonRepeatMode = YandexMusic.Ynison.RepeatMode;

namespace YandexMusicTerminal.Screens;

/// <summary>
/// Makes this computer a device of the Yandex Music account: the phone or web player can send its
/// queue here and the terminal plays the sound. The queue comes from the catalogue through
/// <see cref="QueueBuilder"/>; <see cref="YandexMusic.Ynison.PlayReporter"/> reports what is listened to.
/// </summary>
public sealed class DeviceModeScreen
{
    private const double VolumeStep = 0.05;
    private const long SeekStepMs = 10_000;
    private static readonly TimeSpan ToastLifetime = TimeSpan.FromSeconds(4);
    private readonly IYandexMusicClient _client;
    private readonly IMusicCatalog _catalog;
    private readonly NoticeBoard _notices;
    private readonly RequestLog _log;
    private readonly Lock _toastGate = new();
    private string _toast = string.Empty;
    private DateTime _toastAt;

    /// <summary>Creates the device mode screen.</summary>
    /// <param name="client">The signed-in client used to build queues and report listening.</param>
    /// <param name="catalog">The catalogue that resolves stream URLs for session tracks.</param>
    /// <param name="notices">The board a failure is reported to.</param>
    /// <param name="log">The request journal the raw Ynison frames go to.</param>
    public DeviceModeScreen(IYandexMusicClient client, IMusicCatalog catalog, NoticeBoard notices, RequestLog log)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(notices);
        ArgumentNullException.ThrowIfNull(log);
        _client = client;
        _catalog = catalog;
        _notices = notices;
        _log = log;
    }

    /// <summary>Runs the device until the user presses <c>q</c>/<c>Esc</c> or the session ends.</summary>
    /// <param name="cancellationToken">A token to cancel.</param>
    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        var token = _client.Authentication.Session.AccessToken;
        if (string.IsNullOrWhiteSpace(token))
        {
            _notices.Post(Strings.DeviceFailed(Strings.DeviceNoToken));
            return;
        }

        await using var handler = new YnisonDeviceHandler(_catalog, AudioPlayers.Create());
        var device = new DeviceProfile(
            DeviceIdentity.DisplayName(),
            DeviceType.WebDesktop,
            "ymt",
            UpdateChecker.CurrentVersion,
            Volume: 0.6,
            VolumeSteps: 100,
            CanBePlayer: true,
            CanBeRemoteController: true);
        var options = new YnisonClientOptions
        {
            AppName = device.AppName,
            QueueProvider = new QueueBuilder(_client),
        };

        await using var player = new YnisonPlayer(token, handler, device, DeviceIdentity.GetOrCreate(), options);
        player.FrameReceived += (_, frame) => _log.Write("ynison <--", frame);
        player.FrameSent += (_, frame) => _log.Write("ynison -->", frame);
        player.Error += (_, error) => ShowToast(Strings.RemoteCommandFailed(Format.Truncate(error.Message, 60)));

        using var reporter = new YandexMusic.Ynison.PlayReporter(_client, player, "ymt");
        using var sessionCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var run = Task.Run(() => player.RunAsync(sessionCts.Token), CancellationToken.None);

        try
        {
            await player.WaitForStateAsync(TimeSpan.FromSeconds(10), cancellationToken).ConfigureAwait(false);
        }
        catch (YandexMusicYnisonException ex)
        {
            _notices.Post(Strings.DeviceFailed(ex.Message));
            await StopAsync(sessionCts, run).ConfigureAwait(false);
            return;
        }

        reporter.Start();

        var exit = false;
        var lastProgressAt = DateTime.UtcNow;
        try
        {
            await AnsiConsole.Live(Build(player, handler))
                .AutoClear(true)
                .StartAsync(async live =>
                {
                    while (!exit && !cancellationToken.IsCancellationRequested)
                    {
                        if (run.IsCompleted)
                        {
                            _notices.Post(Strings.DeviceFailed(run.Exception?.GetBaseException().Message ?? Strings.RemoteSessionClosed));
                            exit = true;
                            break;
                        }

                        if (handler.TakeFinished() is { } finished)
                        {
                            _ = ReportFinishedAsync(player, finished);
                        }

                        if (player.IsActive && DateTime.UtcNow - lastProgressAt >= TimeSpan.FromSeconds(1))
                        {
                            lastProgressAt = DateTime.UtcNow;
                            _ = ReportProgressAsync(player, handler);
                        }

                        live.UpdateTarget(Build(player, handler));

                        while (TryReadKey(out var key))
                        {
                            switch (key)
                            {
                                case ConsoleKey.Spacebar or ConsoleKey.P:
                                    await SafeAsync(() => player.PlaybackState?.Status.Paused == false
                                        ? player.PauseAsync(cancellationToken)
                                        : player.PlayAsync(cancellationToken)).ConfigureAwait(false);
                                    break;
                                case ConsoleKey.RightArrow or ConsoleKey.N:
                                    await SafeAsync(() => player.NextTrackAsync(cancellationToken)).ConfigureAwait(false);
                                    break;
                                case ConsoleKey.LeftArrow or ConsoleKey.B:
                                    await SafeAsync(() => player.PreviousTrackAsync(force: false, cancellationToken)).ConfigureAwait(false);
                                    break;
                                case ConsoleKey.OemComma:
                                    await SafeAsync(() => SeekByAsync(player, -SeekStepMs, cancellationToken)).ConfigureAwait(false);
                                    break;
                                case ConsoleKey.OemPeriod:
                                    await SafeAsync(() => SeekByAsync(player, SeekStepMs, cancellationToken)).ConfigureAwait(false);
                                    break;
                                case ConsoleKey.S:
                                    await ToggleShuffleAsync(player, cancellationToken).ConfigureAwait(false);
                                    break;
                                case ConsoleKey.E:
                                    await CycleRepeatAsync(player, cancellationToken).ConfigureAwait(false);
                                    break;
                                case ConsoleKey.UpArrow or ConsoleKey.Add or ConsoleKey.OemPlus:
                                    await AdjustVolumeAsync(player, VolumeStep, cancellationToken).ConfigureAwait(false);
                                    break;
                                case ConsoleKey.DownArrow or ConsoleKey.Subtract or ConsoleKey.OemMinus:
                                    await AdjustVolumeAsync(player, -VolumeStep, cancellationToken).ConfigureAwait(false);
                                    break;
                                case ConsoleKey.A:
                                    await SafeAsync(() => player.ActivateAsync(cancellationToken)).ConfigureAwait(false);
                                    break;
                                case ConsoleKey.R:
                                    await SafeAsync(() => player.ReleaseAsync(cancellationToken)).ConfigureAwait(false);
                                    break;
                                case ConsoleKey.W:
                                    await StartWaveAsync(player, cancellationToken).ConfigureAwait(false);
                                    break;
                                case ConsoleKey.Q or ConsoleKey.Escape:
                                    exit = true;
                                    break;
                            }
                        }

                        await Task.Delay(150, cancellationToken).ConfigureAwait(false);
                    }
                }).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Ctrl+C - exit quietly.
        }

        await StopAsync(sessionCts, run).ConfigureAwait(false);
        reporter.Stop();
    }

    private Panel Build(YnisonPlayer player, YnisonDeviceHandler handler)
    {
        var state = player.PlaybackState;
        var current = state?.CurrentItem;
        var track = current is null
            ? $"[grey]{Strings.DeviceNothing}[/]"
            : $"[bold white]{Markup.Escape(Format.Truncate(current.Title, 48))}[/]";

        var connection = player.ConnectionState switch
        {
            ConnectionState.Active => $"[green]{Strings.DeviceStateActive}[/]",
            ConnectionState.Passive => $"[yellow]{Strings.DeviceStatePassive}[/]",
            ConnectionState.Connecting => $"[blue]{Strings.DeviceStateConnecting}[/]",
            _ => $"[grey]{Strings.DeviceStateDisconnected}[/]",
        };

        var position = current is null
            ? string.Empty
            : player.IsActive
                ? Progress(handler.Position, handler.Duration)
                : Progress(
                    TimeSpan.FromMilliseconds(state!.Status.GetPositionMs()),
                    TimeSpan.FromMilliseconds(state.Status.DurationMs));

        var volume = (int)Math.Round(Math.Clamp(player.Volume, 0, 1) * 100);
        var rows = new List<IRenderable>
        {
            new Markup($"[bold]{Markup.Escape(PlayerDeviceName(player))}[/] [grey]{player.DeviceId}[/]"),
            new Markup($"{connection}   [grey]{Strings.VolumeLabel}[/] [green]{volume,3}%[/]"),
            new Markup(track),
            new Markup($"[grey]{position}[/]"),
            new Markup(ModeLine(state)),
            new Markup(string.Empty),
        };

        if (CurrentToast() is { } toast)
        {
            rows.Add(new Markup($"[grey]{Markup.Escape(toast)}[/]"));
        }
        else
        {
            rows.Add(new Markup(Strings.DeviceKeys));
        }

        return new Panel(new Rows(rows))
            .Header(Strings.DeviceHeader)
            .Border(BoxBorder.Rounded)
            .BorderColor(Color.Cyan1)
            .Padding(2, 1);
    }

    private static string ModeLine(YandexMusic.Ynison.PlaybackState? state)
    {
        if (state is null)
        {
            return string.Empty;
        }

        var shuffle = state.Queue.IsShuffled ? Strings.RemoteShuffleOn : Strings.RemoteShuffleOff;
        var repeat = state.Queue.RepeatMode switch
        {
            YnisonRepeatMode.All => Strings.RemoteRepeatAll,
            YnisonRepeatMode.One => Strings.RemoteRepeatOne,
            _ => Strings.RemoteRepeatNone,
        };
        var counter = state.CurrentItem is null
            ? string.Empty
            : $"   {Strings.TrackCounter(state.Queue.CurrentIndex + 1, state.Queue.Items.Count)}";
        return $"[grey]{Markup.Escape(shuffle)}   {Markup.Escape(repeat)}{Markup.Escape(counter)}[/]";
    }

    private static string PlayerDeviceName(YnisonPlayer player)
        => player.ActiveDevice is { } device && device.Id == player.DeviceId
            ? device.Title
            : DeviceIdentity.DisplayName();

    private static string Progress(TimeSpan position, TimeSpan duration)
        => duration > TimeSpan.Zero
            ? $"{Format.Duration(position)} / {Format.Duration(duration)}"
            : Format.Duration(position);

    private async Task AdjustVolumeAsync(YnisonPlayer player, double delta, CancellationToken cancellationToken)
    {
        var volume = Math.Clamp(player.Volume + delta, 0, 1);
        try
        {
            await player.ReportVolumeAsync(volume, cancellationToken).ConfigureAwait(false);
        }
        catch (YandexMusicException ex)
        {
            ShowToastCore(ex);
        }
    }

    private async Task ToggleShuffleAsync(YnisonPlayer player, CancellationToken cancellationToken)
    {
        if (player.PlaybackState is not { } state)
        {
            return;
        }

        var enabled = !state.Queue.IsShuffled;
        await SafeAsync(() => player.SetShuffleAsync(enabled, cancellationToken)).ConfigureAwait(false);
        ShowToast(enabled ? Strings.RemoteShuffleOn : Strings.RemoteShuffleOff);
    }

    private async Task CycleRepeatAsync(YnisonPlayer player, CancellationToken cancellationToken)
    {
        if (player.PlaybackState is not { } state)
        {
            return;
        }

        var next = state.Queue.RepeatMode switch
        {
            YnisonRepeatMode.None => YnisonRepeatMode.All,
            YnisonRepeatMode.All => YnisonRepeatMode.One,
            _ => YnisonRepeatMode.None,
        };

        await SafeAsync(() => player.SetRepeatAsync(next, cancellationToken)).ConfigureAwait(false);
        ShowToast(next switch
        {
            YnisonRepeatMode.All => Strings.RemoteRepeatAll,
            YnisonRepeatMode.One => Strings.RemoteRepeatOne,
            _ => Strings.RemoteRepeatNone,
        });
    }

    private async Task StartWaveAsync(YnisonPlayer player, CancellationToken cancellationToken)
    {
        if (!player.IsActive)
        {
            await SafeAsync(() => player.ActivateAsync(cancellationToken)).ConfigureAwait(false);
            if (!player.IsActive)
            {
                return;
            }
        }

        await SafeAsync(() => player.StartAsync(
            Source.Wave(["user:onyourwave"]),
            cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    private static async Task SeekByAsync(YnisonPlayer player, long deltaMs, CancellationToken cancellationToken)
    {
        if (player.PlaybackState is not { } state || state.CurrentItem is null)
        {
            return;
        }

        var target = Math.Max(0, state.Status.GetPositionMs() + deltaMs);
        if (state.Status.DurationMs > 0)
        {
            target = Math.Min(target, state.Status.DurationMs);
        }

        await player.SeekAsync(target, cancellationToken).ConfigureAwait(false);
    }

    private Task ReportFinishedAsync(YnisonPlayer player, QueueItem item)
        => SafeAsync(() => player.ReportFinishedAsync(item, CancellationToken.None));

    private Task ReportProgressAsync(YnisonPlayer player, YnisonDeviceHandler handler)
        => SafeAsync(() => player.ReportProgressAsync(
            (long)handler.Position.TotalMilliseconds,
            (long)handler.Duration.TotalMilliseconds,
            CancellationToken.None));

    private async Task SafeAsync(Func<Task> command)
    {
        try
        {
            await command().ConfigureAwait(false);
        }
        catch (YandexMusicException ex)
        {
            // The next incoming state frame restores the panel; a rejected command must not kill it.
            ShowToastCore(ex);
        }
    }

    private void ShowToastCore(YandexMusicException error)
        => ShowToast(Strings.RemoteCommandFailed(Format.Truncate(error.Message, 60)));

    private void ShowToast(string message)
    {
        lock (_toastGate)
        {
            _toast = message;
            _toastAt = DateTime.UtcNow;
        }
    }

    private string? CurrentToast()
    {
        lock (_toastGate)
        {
            return DateTime.UtcNow - _toastAt < ToastLifetime ? _toast : null;
        }
    }

    private static async Task StopAsync(CancellationTokenSource sessionCts, Task run)
    {
        sessionCts.Cancel();
        try
        {
            await run.ConfigureAwait(false);
        }
        catch (Exception)
        {
            // Whatever ended the session, leaving the screen must never exit the app.
        }
    }

    private static bool TryReadKey(out ConsoleKey key)
    {
        key = default;
        try
        {
            if (!Console.KeyAvailable)
            {
                return false;
            }

            key = Console.ReadKey(intercept: true).Key;
            return true;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }
}
