using System.Net.WebSockets;
using YandexMusic.Exceptions;

namespace YandexMusic.Ynison;

/// <summary>What kind of player state report an active device sends over protocol v2.</summary>
internal enum V2ReportKind
{
    Status = 0,
    Options = 1,
    State = 2,
}

/// <summary>Protocol v2 connection, frame decoding and state application of <see cref="YnisonClient"/>.</summary>
public partial class YnisonClient
{
    private const int MaxRememberedRevisions = 64;
    private const string V2ConnectorError = "The Ynison state socket is not connected; start RunAsync first.";

    private sealed class V2FallbackReconnectException : Exception
    {
    }

    private int _activeProtocol;
    private string _v2Revision = string.Empty;
    private readonly Dictionary<string, string> _v2RevisionItems = new(StringComparer.Ordinal);
    private readonly Queue<string> _v2RevisionOrder = new();

    internal bool IsV2Active => (YnisonProtocol)Volatile.Read(ref _activeProtocol) == YnisonProtocol.V2;

    private static YnisonProtocol InitialProtocol(YnisonProtocol protocol)
        => protocol == YnisonProtocol.V1 ? YnisonProtocol.V1 : YnisonProtocol.V2;

    private void InitializeProtocol()
    {
        SetActiveProtocol(InitialProtocol(_options.Protocol));
        ClearV2RevisionState();
    }

    private void ResetSessionState()
    {
        ResetProtocolSelection();
        _latestState = null;
        Volatile.Write(ref _latestStateAt, 0L);
        lock (_stateGate)
        {
            _commandState = null;
            _playbackState = null;
        }
    }

    private void ResetProtocolSelection()
    {
        SetActiveProtocol(InitialProtocol(_options.Protocol));
        ClearV2RevisionState();
    }

    private void SetActiveProtocol(YnisonProtocol protocol)
    {
        var previous = (YnisonProtocol)Interlocked.Exchange(ref _activeProtocol, (int)protocol);
        if (previous != protocol)
        {
            ClearV2RevisionState();
        }
    }

    private void ClearV2RevisionState()
    {
        lock (_stateGate)
        {
            _v2Revision = string.Empty;
            _v2RevisionItems.Clear();
            _v2RevisionOrder.Clear();
        }
    }

    /// <summary>Whether this client can be the sound-playing device of the session.</summary>
    internal virtual bool CanPlayLocally => false;

    /// <summary>Whether this client's connection profile can use the given protocol.</summary>
    /// <param name="protocol">The protocol to check.</param>
    /// <returns><see langword="true"/> when the protocol supports the profile.</returns>
    internal virtual bool IsProtocolSupported(YnisonProtocol protocol) => true;

    /// <summary>Builds the v2 connect command sent right after the state socket connects.</summary>
    /// <returns>The v2 connect request.</returns>
    internal virtual V2PutYnisonStateRequest CreateV2ConnectRequest()
    {
        var device = new V2ConnectDevice(
            DeviceId,
            _options.AppName,
            DeviceType.Web,
            _options.AppName,
            string.Empty,
            CanBePlayer: false,
            CanBeRemoteController: true,
            CanBeVolumeControlled: false,
            Volume: 0.0,
            ConnectionType: ConnectionType.Standard,
            IsActive: false);
        return YnisonV2Protocol.EncodeConnect(device, null, 0);
    }

    private async Task SendV2RequestRawAsync(V2PutYnisonStateRequest request, CancellationToken cancellationToken)
    {
        Task previous;
        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_sendQueueGate)
        {
            previous = _sendQueue;
            _sendQueue = completion.Task;
        }

        try
        {
            await previous.WaitAsync(cancellationToken).ConfigureAwait(false);
            var socket = Volatile.Read(ref _stateSocket) ?? throw new YandexMusicYnisonException(V2ConnectorError);
            var json = YnisonV2Wire.Serialize(request);
            RecordFrame("sent", json);
            Raise(FrameSent, json);
            try
            {
                await socket.SendAsync(json, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is WebSocketException or IOException or ObjectDisposedException or InvalidOperationException)
            {
                throw new YandexMusicYnisonException("Sending the Ynison v2 command failed; the connection dropped.", ex);
            }
        }
        finally
        {
            _ = completion.TrySetResult(true);
        }
    }

    internal async Task SendV2RequestAsync(V2PutYnisonStateRequest request, CancellationToken cancellationToken)
        => await SendV2RequestRawAsync(request, cancellationToken).ConfigureAwait(false);

    internal async Task SendV2ReportBestEffortAsync(V2PutYnisonStateRequest request, CancellationToken cancellationToken)
    {
        if (!IsStateSocketConnected)
        {
            return;
        }

        try
        {
            await SendV2RequestRawAsync(request, cancellationToken).ConfigureAwait(false);
        }
        catch (YandexMusicYnisonException)
        {
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
        }
    }

    internal async Task SendV2ActiveDeviceAsync(string? deviceId, CancellationToken cancellationToken)
    {
        var request = YnisonV2Protocol.CreateRequest(new V2PutYnisonStateRequest
        {
            ActiveDeviceCommand = new V2ActiveDeviceCommand { DeviceId = deviceId },
        });
        await SendV2RequestRawAsync(request, cancellationToken).ConfigureAwait(false);
    }

    internal async Task SendV2VolumeAsync(string deviceId, double volume, CancellationToken cancellationToken)
    {
        var request = YnisonV2Protocol.CreateRequest(new V2PutYnisonStateRequest
        {
            VolumeCommand = new V2VolumeCommand
            {
                DeviceId = deviceId,
                VolumeInfo = new V2DeviceVolume { Volume = Math.Clamp(volume, 0.0, 1.0) },
            },
        });
        await SendV2RequestRawAsync(request, cancellationToken).ConfigureAwait(false);
    }

    private async Task ProcessV2FrameAsync(V2PutYnisonStateResponse response, CancellationToken cancellationToken)
    {
        var now = NowMs();
        if (response.FullState is { } fullState)
        {
            ApplyV2FullState(fullState, now);
            return;
        }

        if (response.ActiveDeviceUpdate is { FullState: { } handover })
        {
            ApplyV2FullState(handover, now);
            return;
        }

        if (response.ForwardedPlayerStateCommand is { } stateCommand)
        {
            ApplyV2StateCommand(stateCommand, now);
            return;
        }

        if (response.DeviceStatesUpdate is { } devicesUpdate)
        {
            ApplyV2DevicesUpdate(devicesUpdate);
            return;
        }

        if (response.ForwardedPlayerCommand is { } playerCommand)
        {
            await ApplyV2ForwardedCommandAsync(playerCommand, cancellationToken).ConfigureAwait(false);
            return;
        }

        EnsureV2InitialState();
    }

    private void EnsureV2InitialState()
    {
        PlaybackState? previous;
        PlaybackState next;
        lock (_stateGate)
        {
            previous = _playbackState;
            if (previous is not null)
            {
                return;
            }

            next = new PlaybackState();
            _playbackState = next;
        }

        PublishState(previous, next);
        SetConnectionState(YandexMusic.Ynison.ConnectionState.Passive);
        OnPlaybackStateApplied(previous, next, fromServer: true);
    }

    private void ApplyV2FullState(V2FullState fullState, long now)
    {
        var version = YnisonV2Protocol.DecodeVersion(fullState.PlayerState?.Version);
        var playerState = fullState.PlayerState?.State;
        var statusMessage = playerState?.PlayingStatus;
        var status = statusMessage is null
            ? null
            : YnisonV2Protocol.DecodeStatus(statusMessage, version, version.TimestampMs, now);
        var queue = playerState is not null && playerState.Queue is not null
            ? YnisonV2QueueCodec.DecodeQueue(playerState, version)
            : null;
        var devices = YnisonV2Protocol.DecodeDevices(fullState.Devices);
        var activeId = string.IsNullOrEmpty(fullState.ActiveDeviceId) ? null : fullState.ActiveDeviceId;
        PlaybackState? previous;
        PlaybackState next;
        lock (_stateGate)
        {
            previous = _playbackState;
            var baseState = previous ?? new PlaybackState();
            next = new PlaybackState
            {
                Queue = queue ?? baseState.Queue,
                Status = status ?? baseState.Status,
                Devices = devices,
                ActiveDeviceId = activeId,
                RawV2State = playerState ?? baseState.RawV2State,
            };
            _playbackState = next;
            if (version.Id.Length > 0)
            {
                _v2Revision = version.Id;
                RememberV2RevisionLocked(version.Id, next.Queue);
            }
        }

        PublishState(previous, next);
        SetConnectionState(CanPlayLocally && string.Equals(activeId, DeviceId, StringComparison.Ordinal)
            ? YandexMusic.Ynison.ConnectionState.Active
            : YandexMusic.Ynison.ConnectionState.Passive);
        OnPlaybackStateApplied(previous, next, fromServer: true);
    }

    private void ApplyV2StateCommand(V2PlayerStateCommand command, long now)
    {
        var version = YnisonV2Protocol.DecodeVersion(command.Version);
        PlaybackState? previous;
        PlaybackState next;
        var changed = false;
        lock (_stateGate)
        {
            previous = _playbackState;
            var baseState = previous ?? new PlaybackState();
            var status = baseState.Status;
            var queue = baseState.Queue;
            var rawState = baseState.RawV2State;
            if (command.UpdatePlayingStatus is { } playingStatus)
            {
                status = YnisonV2Protocol.DecodeStatus(playingStatus, version, now, now);
                rawState = rawState is null ? null : rawState with { PlayingStatus = playingStatus };
                changed = true;
            }
            else if (command.UpdateOptions is { } options)
            {
                queue = YnisonQueueOps.Normalize(queue with
                {
                    RepeatMode = YnisonV2QueueCodec.DecodeRepeat(options.RepeatMode),
                    Shuffle = YnisonV2QueueCodec.DecodeShuffleIndices(options),
                    Version = version,
                });
                rawState = rawState is null ? null : rawState with { Options = options };
                changed = true;
            }
            else if (command.UpdateState is { } playerState)
            {
                if (playerState.PlayingStatus is { } stateStatus)
                {
                    status = YnisonV2Protocol.DecodeStatus(stateStatus, version, now, now);
                }

                if (playerState.Queue is not null)
                {
                    queue = YnisonV2QueueCodec.DecodeQueue(playerState, version);
                }

                rawState = playerState;
                changed = true;
            }

            if (!changed)
            {
                if (previous is not null)
                {
                    return;
                }

                next = baseState;
            }
            else
            {
                next = new PlaybackState
                {
                    Queue = queue,
                    Status = status,
                    Devices = baseState.Devices,
                    ActiveDeviceId = baseState.ActiveDeviceId,
                    RawV2State = rawState,
                };
            }

            _playbackState = next;
            if (version.Id.Length > 0)
            {
                _v2Revision = version.Id;
                RememberV2RevisionLocked(version.Id, next.Queue);
            }
        }

        if (!changed && previous is not null)
        {
            return;
        }

        PublishState(previous, next);
        OnPlaybackStateApplied(previous, next, fromServer: true);
    }

    private void ApplyV2DevicesUpdate(V2DeviceStatesUpdate update)
    {
        var changed = YnisonV2Protocol.DecodeDevices(update.Devices);
        PlaybackState? previous;
        PlaybackState next;
        lock (_stateGate)
        {
            previous = _playbackState;
            var baseState = previous ?? new PlaybackState();
            var changedById = changed.ToDictionary(device => device.Id, StringComparer.Ordinal);
            var merged = new List<PlaybackDevice>(baseState.Devices.Count + changed.Count);
            foreach (var device in baseState.Devices)
            {
                if (changedById.Remove(device.Id, out var replacement))
                {
                    merged.Add(replacement);
                }
                else
                {
                    merged.Add(device);
                }
            }

            merged.AddRange(changedById.Values);
            next = new PlaybackState
            {
                Queue = baseState.Queue,
                Status = baseState.Status,
                Devices = merged,
                ActiveDeviceId = baseState.ActiveDeviceId,
                RawV2State = baseState.RawV2State,
            };
            _playbackState = next;
        }

        PublishState(previous, next);
        OnPlaybackStateApplied(previous, next, fromServer: true);
    }

    private async Task ApplyV2ForwardedCommandAsync(V2PlayerCommand command, CancellationToken cancellationToken)
    {
        if (!TryValidateV2Command(command, out var error))
        {
            RaiseError(error!);
            return;
        }

        var state = PlaybackState;
        if (state is null
            || !CanPlayLocally
            || !string.Equals(state.ActiveDeviceId, DeviceId, StringComparison.Ordinal))
        {
            return;
        }

        if (!V2RevisionMatches(command.ExpectedRevision, state.Queue))
        {
            RaiseError(new YandexMusicYnisonConflictException(
                "The command refers to a previous queue state."));
            return;
        }

        try
        {
            await ApplyV2LocalCommandAsync(command, fromServer: false, cancellationToken: cancellationToken).ConfigureAwait(false);
        }
        catch (YandexMusicYnisonException ex)
        {
            RaiseError(ex);
        }
    }

}
