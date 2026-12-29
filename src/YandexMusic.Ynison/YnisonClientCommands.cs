using YandexMusic.Exceptions;

namespace YandexMusic.Ynison;

/// <summary>
/// Protocol-independent playback state, events and commands of <see cref="YnisonClient"/>.
/// </summary>
public partial class YnisonClient
{
    private static readonly HashSet<Capability> V1Capabilities = new()
    {
        Capability.Playback,
        Capability.PlaybackSpeed,
        Capability.Repeat,
        Capability.Shuffle,
        Capability.EditQueue,
        Capability.PlayQueue,
        Capability.Volume,
        Capability.Transfer,
        Capability.MuteEvents,
    };

    private readonly object _stateGate = new();
    private PutYnisonStateResponse? _commandState;
    private PlaybackState? _playbackState;
    private int _connectionState;
    private long _buildNumber;
    private YnisonFrameRecorder? _frameRecorder;

    /// <inheritdoc />
    public event EventHandler<PlaybackState>? PlaybackChanged;

    /// <inheritdoc />
    public event EventHandler<Queue>? QueueChanged;

    /// <inheritdoc />
    public event EventHandler<IReadOnlyList<PlaybackDevice>>? DevicesChanged;

    /// <inheritdoc />
    public event EventHandler<PlaybackDevice?>? ActiveDeviceChanged;

    /// <inheritdoc />
    public event EventHandler<ConnectionState>? ConnectionChanged;

    /// <inheritdoc />
    public event EventHandler<Exception>? Error;

    /// <inheritdoc />
    public PlaybackState? PlaybackState => Volatile.Read(ref _playbackState);

    /// <inheritdoc />
    public ConnectionState ConnectionState => (ConnectionState)Volatile.Read(ref _connectionState);

    /// <inheritdoc />
    public IReadOnlySet<Capability> Capabilities => IsV2Active ? V2Capabilities : V1Capabilities;

    /// <inheritdoc />
    public PlaybackDevice? ActiveDevice => PlaybackState?.ActiveDevice;

    /// <inheritdoc />
    public QueueItem? CurrentItem => PlaybackState?.CurrentItem;

    /// <inheritdoc />
    public void UpdateToken(string token)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        Volatile.Write(ref _token, token);
    }

    /// <inheritdoc />
    public void RecordFrames(YnisonFrameRecorder? recorder) => Volatile.Write(ref _frameRecorder, recorder);

    /// <summary>Applies a server state frame to the public snapshot and raises the change events.</summary>
    /// <param name="response">The received raw frame.</param>
    internal void ApplyServerFrame(PutYnisonStateResponse response)
    {
        var now = NowMs();
        PlaybackState? previous;
        PlaybackState next;
        lock (_stateGate)
        {
            previous = _playbackState;
            _commandState = response;
            next = YnisonStateMapper.DecodeState(response, now);
            _playbackState = next;
        }

        PublishState(previous, next);
        SetConnectionState(string.Equals(next.ActiveDeviceId, DeviceId, StringComparison.Ordinal)
            ? YandexMusic.Ynison.ConnectionState.Active
            : YandexMusic.Ynison.ConnectionState.Passive);
        OnPlaybackStateApplied(previous, next, fromServer: true);
    }

    /// <summary>
    /// Called after a state frame or a locally applied request updated the public snapshot,
    /// outside the state lock. A player overrides it to drive its handler.
    /// </summary>
    /// <param name="previous">The snapshot before the update.</param>
    /// <param name="next">The updated snapshot.</param>
    /// <param name="fromServer">Whether the update came from a server frame.</param>
    protected virtual void OnPlaybackStateApplied(PlaybackState? previous, PlaybackState next, bool fromServer)
    {
    }

    /// <summary>Applies a sent request to the local command state optimistically.</summary>
    /// <param name="request">The request that was sent.</param>
    /// <param name="publish">Whether to raise the change events; measurements update the snapshot silently.</param>
    internal void ApplyOptimistic(PutYnisonStateRequest request, bool publish = true)
    {
        if (IsV2Active || request.UpdateFullState is null
            && request.UpdateActiveDevice is null
            && request.UpdatePlayingStatus is null
            && request.UpdatePlayerState is null
            && request.UpdateVolumeInfo is null
            && request.UpdateVolume is null)
        {
            return;
        }

        var now = NowMs();
        PlaybackState? previous;
        PlaybackState next;
        lock (_stateGate)
        {
            previous = _playbackState;
            var raw = _commandState ?? LatestState ?? new PutYnisonStateResponse(null);
            var playerState = raw.PlayerState;
            var activeId = raw.ActiveDeviceIdOptional;
            var devices = raw.Devices;

            if (request.UpdateFullState is { } full)
            {
                playerState = full.PlayerState;
                if (full.IsCurrentlyActive)
                {
                    activeId = DeviceId;
                }
            }

            if (request.UpdatePlayingStatus?.PlayingStatus is { } status && playerState is not null)
            {
                playerState = playerState with { Status = status };
            }

            if (request.UpdatePlayerState?.PlayerState is { } newPlayerState)
            {
                playerState = newPlayerState;
            }

            if (request.UpdateActiveDevice is { } active)
            {
                activeId = active.DeviceIdOptional ?? string.Empty;
            }

            if (request.UpdateVolumeInfo is { } volumeInfo && !string.IsNullOrEmpty(volumeInfo.DeviceId))
            {
                devices = devices.Select(device =>
                    string.Equals(device.Info?.DeviceId, volumeInfo.DeviceId, StringComparison.Ordinal)
                        ? device with
                        {
                            VolumeInfo = volumeInfo.VolumeInfo,
                            Volume = volumeInfo.VolumeInfo?.Volume ?? device.Volume,
                        }
                        : device).ToList();
            }

            if (request.UpdateVolume is { } legacyVolume && !string.IsNullOrEmpty(legacyVolume.DeviceId))
            {
                devices = devices.Select(device =>
                    string.Equals(device.Info?.DeviceId, legacyVolume.DeviceId, StringComparison.Ordinal)
                        ? device with { Volume = legacyVolume.Volume }
                        : device).ToList();
            }

            raw = raw with
            {
                PlayerState = playerState,
                ActiveDeviceIdOptional = activeId,
                Devices = devices,
                TimestampMs = now,
                Rid = request.Rid,
            };
            _commandState = raw;
            next = YnisonStateMapper.DecodeState(raw, now);
            _playbackState = next;
        }

        if (publish)
        {
            PublishState(previous, next);
        }

        OnPlaybackStateApplied(previous, next, fromServer: false);
    }

    /// <summary>Changes the connection state and raises <see cref="ConnectionChanged"/> when it differs.</summary>
    /// <param name="state">The new state.</param>
    internal void SetConnectionState(ConnectionState state)
    {
        var previous = (ConnectionState)Interlocked.Exchange(ref _connectionState, (int)state);
        if (previous != state)
        {
            RaiseHandler(ConnectionChanged, state);
        }
    }

    /// <summary>Raises the non-fatal error event, isolating a failing listener.</summary>
    /// <param name="error">The error to report.</param>
    internal void RaiseError(Exception error) => RaiseHandler(Error, error);

    /// <summary>Writes a frame to the active recorder, when one is attached.</summary>
    /// <param name="direction">The direction: <c>sent</c> or <c>received</c>.</param>
    /// <param name="frame">The raw frame text.</param>
    internal void RecordFrame(string direction, string frame)
    {
        var recorder = Volatile.Read(ref _frameRecorder);
        recorder?.Record(direction, frame);
    }

    private async Task SendStatusAsync(PlaybackStatus status, CancellationToken cancellationToken)
    {
        var version = YnisonStateMapper.NewVersion(DeviceId);
        var request = YnisonRequests.StampRequest(
            new PutYnisonStateRequest(UpdatePlayingStatus: new UpdatePlayingStatus(YnisonStateMapper.EncodeStatus(status, version))));
        await SendAsync(request, cancellationToken).ConfigureAwait(false);
    }

    private async Task SendPlayerStateAsync(
        PlaybackState state,
        Queue queue,
        PlaybackStatus status,
        CancellationToken cancellationToken)
    {
        var statusVersion = YnisonStateMapper.NewVersion(DeviceId);
        var rawStatus = YnisonStateMapper.EncodeStatus(status, statusVersion);
        var rawQueue = YnisonStateMapper.EncodeQueue(queue, DeviceId);
        var rawState = new PlayerState(
            rawStatus,
            rawQueue,
            state.RawResponse?.PlayerState?.PlayerQueueInjectOptional);
        var request = YnisonRequests.StampRequest(
            new PutYnisonStateRequest(UpdatePlayerState: new UpdatePlayerState(rawState)));
        await SendAsync(request, cancellationToken).ConfigureAwait(false);
    }

    private PlaybackState RequirePublicState()
        => PlaybackState ?? throw new YandexMusicYnisonConnectionClosedException(
            "No Ynison state has been received yet; await WaitForStateAsync before sending commands.");

    private static void RequireActiveDevice(PlaybackState state)
    {
        if (string.IsNullOrEmpty(state.ActiveDeviceId) || state.ActiveDevice is null)
        {
            throw new YandexMusicYnisonNoActiveDeviceException(
                "There is no active device, so playback cannot be controlled.");
        }
    }

    private static void CheckExpected(Queue current, Queue? expected)
    {
        if (expected is not null && !YnisonStateMapper.QueueMatchesExpected(expected, current))
        {
            throw new YandexMusicYnisonConflictException("The queue has changed since the expected snapshot was taken.");
        }
    }

    private static PlaybackStatus FreezeStatus(PlaybackStatus status, long nowMs)
        => status with { PositionMs = status.GetPositionMs(nowMs), TimestampMs = nowMs };

    private static PlaybackStatus RestartStatus(PlaybackStatus status, Queue queue, bool? paused, bool resetSpeed)
    {
        var item = queue.CurrentItem;
        return status with
        {
            PositionMs = 0,
            DurationMs = item?.DurationMs ?? 0,
            Paused = paused ?? status.Paused,
            Speed = resetSpeed ? 1.0 : status.Speed,
            TimestampMs = NowMs(),
        };
    }

    private void PublishState(PlaybackState? previous, PlaybackState next)
    {
        RaiseHandler(PlaybackChanged, next);
        if (previous is null || !QueueEquals(previous.Queue, next.Queue))
        {
            RaiseHandler(QueueChanged, next.Queue);
        }

        if (previous is null || !DevicesEqual(previous.Devices, next.Devices))
        {
            RaiseHandler(DevicesChanged, next.Devices);
        }

        if (previous is null || !string.Equals(previous.ActiveDeviceId, next.ActiveDeviceId, StringComparison.Ordinal))
        {
            RaiseHandler(ActiveDeviceChanged, next.ActiveDevice);
        }
    }

    private static bool QueueEquals(Queue a, Queue b)
    {
        if (a.Type != b.Type || a.CurrentIndex != b.CurrentIndex || a.LiveIndex != b.LiveIndex
            || a.RepeatMode != b.RepeatMode || a.Items.Count != b.Items.Count
            || a.Id != b.Id || a.Version.Id != b.Version.Id || a.Version.DeviceId != b.Version.DeviceId
            || a.Version.TimestampMs != b.Version.TimestampMs || a.Wave?.SessionId != b.Wave?.SessionId
            || (a.Shuffle?.Count ?? 0) != (b.Shuffle?.Count ?? 0))
        {
            return false;
        }

        for (var i = 0; i < a.Items.Count; i++)
        {
            if (!a.Items[i].SameItem(b.Items[i]) || a.Items[i].Title != b.Items[i].Title)
            {
                return false;
            }
        }

        if (a.Shuffle is not null && b.Shuffle is not null)
        {
            for (var i = 0; i < a.Shuffle.Count; i++)
            {
                if (a.Shuffle[i] != b.Shuffle[i])
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static bool DevicesEqual(IReadOnlyList<PlaybackDevice> a, IReadOnlyList<PlaybackDevice> b)
    {
        if (a.Count != b.Count)
        {
            return false;
        }

        for (var i = 0; i < a.Count; i++)
        {
            var x = a[i];
            var y = b[i];
            if (x.Id != y.Id || x.Title != y.Title || x.Type != y.Type || x.Volume != y.Volume
                || x.IsOffline != y.IsOffline || x.CanBePlayer != y.CanBePlayer
                || x.VolumeVersion.TimestampMs != y.VolumeVersion.TimestampMs)
            {
                return false;
            }
        }

        return true;
    }

    private void RaiseHandler<T>(EventHandler<T>? handler, T value)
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
            ListenerError?.Invoke(this, ex);
        }
    }

    private static long NowMs() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
}
