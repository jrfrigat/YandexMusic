using YandexMusic.Exceptions;

namespace YandexMusic.Ynison;

/// <summary>Protocol v2 playback reporting of <see cref="YnisonPlayer"/>.</summary>
public partial class YnisonPlayer
{
    internal override bool CanPlayLocally
        => _device.CanBePlayer && _device.ConnectionType != ConnectionType.Spectator;

    internal override bool IsProtocolSupported(YnisonProtocol protocol)
        => protocol == YnisonProtocol.V2 || _device.ConnectionType == ConnectionType.Standard;

    internal override V2PutYnisonStateRequest CreateV2ConnectRequest()
    {
        PlaybackState? state;
        bool active;
        double volume;
        lock (_sync)
        {
            active = _isActive && _releaseWaiter is null;
            state = PlaybackState;
            volume = _volume;
        }

        PlaybackState? snapshotState = null;
        long actionMs = 0;
        if (active && state is not null && state.Queue.Items.Count > 0)
        {
            var now = NowMs();
            var version = new StateVersion(YnisonV2Protocol.NewRevision(), DeviceId, now);
            var status = state.Status with
            {
                PositionMs = state.Status.GetPositionMs(now),
                TimestampMs = now,
                Version = version,
            };
            snapshotState = state with
            {
                Queue = state.Queue with { Version = version },
                Status = status,
            };
            actionMs = now;
        }

        var device = new V2ConnectDevice(
            DeviceId,
            _device.Title,
            _device.Type,
            _device.AppName,
            _device.AppVersion,
            _device.CanBePlayer,
            _device.CanBeRemoteController,
            _device.VolumeSteps > 0,
            volume,
            _device.ConnectionType,
            active);
        return YnisonV2Protocol.EncodeConnect(device, snapshotState, actionMs);
    }

    private async Task ReportProgressV2Async(long positionMs, long durationMs, CancellationToken cancellationToken)
    {
        PlaybackState? before;
        PlaybackStatus? status = null;
        var shouldSend = false;
        lock (_sync)
        {
            var state = PlaybackState;
            if (!_isActive || _isLoading || state is null || state.CurrentItem is not { } item)
            {
                return;
            }

            var now = NowMs();
            status = MeasureStatus(state.Status, item, positionMs, durationMs, now);
            if (positionMs > 0)
            {
                _errorCount = 0;
            }

            before = state;
            shouldSend = !IsProgressExpected(state, status, item, now);
        }

        V2PutYnisonStateRequest? request = null;
        PlaybackState? after;
        _ = Interlocked.Increment(ref _suppressHandler);
        try
        {
            request = PrepareV2StatusReport(status!, publish: false);
            after = PlaybackState;
        }
        finally
        {
            _ = Interlocked.Decrement(ref _suppressHandler);
        }

        if (after is not null)
        {
            RaiseInternal(Measured, new PlaybackMeasuredEventArgs(before!, after));
        }

        if (shouldSend && IsStateSocketConnected && request is not null)
        {
            await SendV2ReportBestEffortAsync(request, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task ReportPausedV2Async(bool paused, long? positionMs, CancellationToken cancellationToken)
    {
        PlaybackStatus? status = null;
        lock (_sync)
        {
            if (!_isActive)
            {
                return;
            }

            var state = PlaybackState;
            if (state is null || state.CurrentItem is null || state.Status.Paused == paused)
            {
                return;
            }

            var now = NowMs();
            var updated = FreezeStatus(state.Status, now);
            if (positionMs is long position)
            {
                updated = MeasureStatus(updated, state.CurrentItem, position, updated.DurationMs, now);
            }

            if (!paused && updated.DurationMs > 0 && updated.PositionMs >= updated.DurationMs)
            {
                updated = updated with { PositionMs = 0 };
            }

            status = updated with { Paused = paused, TimestampMs = now };
            if (paused)
            {
                CancelExtension(clearWaiting: false);
                _pendingAdvance = PendingAdvance.None;
            }
        }

        V2PutYnisonStateRequest request;
        _ = Interlocked.Increment(ref _suppressHandler);
        try
        {
            request = PrepareV2StatusReport(status!, publish: true);
        }
        finally
        {
            _ = Interlocked.Decrement(ref _suppressHandler);
        }

        await SendV2ReportBestEffortAsync(request, cancellationToken).ConfigureAwait(false);
    }

    private async Task ReportVolumeV2Async(double volume, CancellationToken cancellationToken)
    {
        var clamped = Math.Clamp(volume, 0.0, 1.0);
        var steps = _device.VolumeSteps;
        var tolerance = steps > 0 ? 0.5 / steps : VolumePrecision;
        lock (_sync)
        {
            if (Math.Abs(clamped - _volume) <= tolerance)
            {
                return;
            }

            _volume = clamped;
        }

        ApplyV2VolumeLocal(DeviceId, clamped);
        if (IsStateSocketConnected)
        {
            try
            {
                await SendV2VolumeAsync(DeviceId, clamped, cancellationToken).ConfigureAwait(false);
            }
            catch (YandexMusicYnisonException)
            {
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
            }
        }

        InvokeSetVolume(clamped, force: true);
    }

    private async Task CommitQueueStateV2Async(
        Queue queue,
        PlaybackStatus status,
        bool reload,
        bool suppressHandler,
        CancellationToken cancellationToken)
    {
        if (reload)
        {
            lock (_sync)
            {
                _reloadPending = true;
            }
        }

        V2PutYnisonStateRequest request;
        if (suppressHandler)
        {
            _ = Interlocked.Increment(ref _suppressHandler);
            try
            {
                request = PrepareV2StateReport(queue, status, publish: true);
            }
            finally
            {
                _ = Interlocked.Decrement(ref _suppressHandler);
            }
        }
        else
        {
            request = PrepareV2StateReport(queue, status, publish: true);
        }

        await SendV2ReportBestEffortAsync(request, cancellationToken).ConfigureAwait(false);
    }
}
