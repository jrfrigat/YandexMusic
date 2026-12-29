using YandexMusic.Exceptions;

namespace YandexMusic.Ynison;

/// <summary>
/// A Ynison device that can play sound. It controls the application's audio through a
/// <see cref="PlayerHandler"/>, keeps the session's queue and chooses the next item when a track
/// finishes or fails. It also exposes everything <see cref="YnisonClient"/> does: on the active
/// device commands apply immediately, on a passive one they are sent to the active device.
/// </summary>
public partial class YnisonPlayer : YnisonClient
{
    private const double VolumePrecision = 1e-4;
    private const int MaxVolumeSteps = 1000;
    private const int MaxExtensionDelaySeconds = 30;
    private const long ExtensionTimeoutMs = 300_000;
    private const long ProgressToleranceMs = 2000;
    private const long SeekToleranceMs = 500;

    private readonly PlayerHandler _handler;
    private readonly DeviceProfile _device;
    private readonly YnisonClientOptions _playerOptions;
    private readonly PlayerSettings _settings;
    private readonly TimeSpan _activationTimeout;
    private readonly object _sync = new();
    private readonly object _handlerGate = new();

    private bool _isActive;
    private double _volume;
    private UpdateVersion? _volumeVersion;
    private double _handlerVolume = double.NaN;
    private double _handlerSpeed = 1.0;
    private long _handlerSequence;
    private QueueItem? _loadedItem;
    private int _loadedIndex = -1;
    private bool _isLoading;
    private bool _reloadPending;
    private int _suppressHandler;
    private int _errorCount;
    private TaskCompletionSource<bool>? _activationWaiter;
    private TaskCompletionSource<bool>? _releaseWaiter;
    private Queue? _extendingQueue;
    private TaskCompletionSource<bool>? _extensionCancel;
    private Task? _extensionTask;
    private long? _starvedAtMs;
    private PendingAdvance _pendingAdvance;
    private int _disposed;

    /// <summary>Creates a player with a deterministic device id and default options.</summary>
    /// <param name="token">The OAuth token of the account.</param>
    /// <param name="handler">Controls the application's sound.</param>
    /// <param name="device">Describes this device to other clients.</param>
    /// <param name="deviceId">
    /// This device's identifier in the Ynison session; fix it across runs. Two players of the same
    /// account must use different ids. Generated from the token when <see langword="null"/> or empty.
    /// </param>
    /// <param name="options">The client options, or <see langword="null"/> for defaults. The device
    /// application name from <paramref name="device"/> is used for the handshake.</param>
    public YnisonPlayer(
        string token,
        PlayerHandler handler,
        DeviceProfile device,
        string? deviceId = null,
        YnisonClientOptions? options = null)
        : this(token, handler, device, deviceId, options, new ClientWebSocketYnisonSocketFactory())
    {
    }

    internal YnisonPlayer(
        string token,
        PlayerHandler handler,
        DeviceProfile device,
        string? deviceId,
        YnisonClientOptions? options,
        IYnisonSocketFactory socketFactory,
        TimeSpan? activationTimeout = null)
        : base(token, ResolveDeviceId(deviceId, token), EffectiveOptions(options, ValidateDevice(device)), socketFactory)
    {
        ArgumentNullException.ThrowIfNull(handler);
        _handler = handler;
        _device = device;
        _playerOptions = EffectiveOptions(options, device);
        _settings = _playerOptions.PlayerSettings ?? new PlayerSettings();
        _activationTimeout = activationTimeout ?? TimeSpan.FromSeconds(5);
        _volume = device.Volume;
        if (_device.ConnectionType != ConnectionType.Standard && _playerOptions.Protocol == YnisonProtocol.V1)
        {
            throw new YandexMusicYnisonUnsupportedException(
                $"Protocol v1 does not support the {_device.ConnectionType} connection type.");
        }
    }

    /// <summary>Raised after a natural finish was reported and before the next item is chosen.</summary>
    internal event EventHandler<PlaybackState>? Finished;

    /// <summary>Raised when <see cref="ReportProgressAsync"/> refined the position of the current item.</summary>
    internal event EventHandler<PlaybackMeasuredEventArgs>? Measured;

    /// <summary>Whether this device is playing sound; survives a connection drop.</summary>
    public bool IsActive
    {
        get
        {
            lock (_sync)
            {
                return _isActive;
            }
        }
    }

    /// <summary>This device's volume in the range [0.0, 1.0].</summary>
    public double Volume
    {
        get
        {
            lock (_sync)
            {
                return _volume;
            }
        }
    }

    /// <summary>The background wave continuation request, when one is running.</summary>
    internal Task? ExtensionTask
    {
        get
        {
            lock (_sync)
            {
                return _extensionTask;
            }
        }
    }

    /// <inheritdoc />
    public override Task SendAsync(PutYnisonStateRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (IsV2Active)
        {
            throw new YandexMusicYnisonUnsupportedException(
                "Raw Ynison v1 state updates are not available under protocol v2.");
        }

        bool active;
        lock (_sync)
        {
            active = _isActive;
        }

        if (!active)
        {
            return base.SendAsync(request, cancellationToken);
        }

        // The sound plays here: apply the change locally right away and treat the socket as
        // best-effort. The full state sent on reconnect flushes edits made while offline.
        ApplyOptimistic(request);
        return SendActiveCoreAsync(request, cancellationToken);
    }

    private async Task SendActiveCoreAsync(PutYnisonStateRequest request, CancellationToken cancellationToken)
    {
        if (!IsStateSocketConnected)
        {
            return;
        }

        try
        {
            await SendRequestRawAsync(request, cancellationToken).ConfigureAwait(false);
        }
        catch (YandexMusicYnisonException)
        {
            // The connection loop reconnects and sends the full state, including this edit.
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
        }
    }

    private static string ResolveDeviceId(string? deviceId, string token)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        return string.IsNullOrWhiteSpace(deviceId)
            ? YnisonRequests.GenerateDeviceId("yandex-music-ynison-player:" + token)
            : deviceId;
    }

    private static DeviceProfile ValidateDevice(DeviceProfile device)
    {
        ArgumentNullException.ThrowIfNull(device);
        if (double.IsNaN(device.Volume) || device.Volume is < 0 or > 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(device),
                device.Volume,
                "Device volume must be in [0.0, 1.0].");
        }

        if (device.VolumeSteps is < 0 or > MaxVolumeSteps)
        {
            throw new ArgumentOutOfRangeException(
                nameof(device),
                device.VolumeSteps,
                $"Device volume steps must be in [0, {MaxVolumeSteps}].");
        }

        return device;
    }

    private static YnisonClientOptions EffectiveOptions(YnisonClientOptions? options, DeviceProfile device)
    {
        var effective = options ?? new YnisonClientOptions();
        return effective with { AppName = device.AppName };
    }

    private void RaiseInternal<T>(EventHandler<T>? handler, T value)
    {
        if (handler is null)
        {
            return;
        }

        try
        {
            handler(this, value);
        }
        catch (Exception ex)
        {
            RaiseError(ex);
        }
    }

    private static long NowMs() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
}

/// <summary>The snapshots around a playback position measurement.</summary>
/// <param name="Previous">The snapshot before the measurement.</param>
/// <param name="Current">The snapshot after the measurement.</param>
internal sealed class PlaybackMeasuredEventArgs(PlaybackState previous, PlaybackState current) : EventArgs
{
    /// <summary>The snapshot before the measurement.</summary>
    public PlaybackState Previous { get; } = previous;

    /// <summary>The snapshot after the measurement.</summary>
    public PlaybackState Current { get; } = current;
}

