namespace YandexMusic.Ynison;

/// <summary>Full-state restoration and shared playback helpers of the player.</summary>
public partial class YnisonPlayer
{
    /// <inheritdoc />
    protected override PutYnisonStateRequest CreateConnectRequest()
    {
        PlaybackState? state;
        double volume;
        UpdateVersion? volumeVersion;
        bool active;
        lock (_sync)
        {
            state = PlaybackState;
            volume = _volume;
            volumeVersion = _volumeVersion;
            active = _isActive && _releaseWaiter is null;
        }

        PlayerState playerState;
        if (state is not null && state.Queue.Items.Count > 0)
        {
            var now = NowMs();
            var status = state.Status with
            {
                PositionMs = state.Status.GetPositionMs(now),
                TimestampMs = now,
            };
            var rawStatus = YnisonStateMapper.EncodeStatus(status, YnisonStateMapper.NewVersion(DeviceId));
            var rawQueue = YnisonStateMapper.EncodeQueue(state.Queue, DeviceId);
            playerState = new PlayerState(rawStatus, rawQueue, state.RawResponse?.PlayerState?.PlayerQueueInjectOptional);
        }
        else
        {
            playerState = YnisonRequests.CreateUpdateFullStateRequest(DeviceId, _device.AppName)
                .UpdateFullState!.PlayerState!;
        }

        var full = new UpdateFullState(
            PlayerState: playerState,
            IsCurrentlyActive: active,
            Device: new UpdateDevice(
                Info: new DeviceInfo(DeviceId, _device.Title, _device.Type, _device.AppName, _device.AppVersion),
                Volume: volume,
                Capabilities: new DeviceCapabilities(
                    _device.CanBePlayer,
                    _device.CanBeRemoteController,
                    _device.VolumeSteps),
                VolumeInfo: new DeviceVolume(volume, volumeVersion)));
        return YnisonRequests.StampRequest(new PutYnisonStateRequest(UpdateFullState: full));
    }

    private void FinishQueue(bool isStarved)
    {
        PutYnisonStateRequest? request = null;
        PlaybackStatus? v2Status = null;
        lock (_sync)
        {
            var state = PlaybackState;
            if (state is null)
            {
                return;
            }

            var now = NowMs();
            var status = state.Status with
            {
                PositionMs = state.Status.DurationMs,
                Paused = true,
                TimestampMs = now,
            };
            _pendingAdvance = PendingAdvance.None;
            _starvedAtMs = isStarved ? now : null;
            if (IsV2Active)
            {
                v2Status = status;
            }
            else
            {
                request = BuildStatusRequest(status);
            }
        }

        if (IsV2Active)
        {
            V2PutYnisonStateRequest? v2Request = null;
            _ = Interlocked.Increment(ref _suppressHandler);
            try
            {
                v2Request = PrepareV2StatusReport(v2Status!, publish: true);
            }
            catch (Exception ex)
            {
                RaiseError(ex);
                return;
            }
            finally
            {
                _ = Interlocked.Decrement(ref _suppressHandler);
            }

            Forget(SendV2ReportBestEffortAsync(v2Request!, CancellationToken.None));
            return;
        }

        Task task;
        _ = Interlocked.Increment(ref _suppressHandler);
        try
        {
            task = SendAsync(request!, CancellationToken.None);
        }
        catch (Exception ex)
        {
            RaiseError(ex);
            return;
        }
        finally
        {
            _ = Interlocked.Decrement(ref _suppressHandler);
        }

        Forget(task);
    }

    private PutYnisonStateRequest BuildStatusRequest(PlaybackStatus status)
    {
        var version = YnisonStateMapper.NewVersion(DeviceId);
        return YnisonRequests.StampRequest(new PutYnisonStateRequest(
            UpdatePlayingStatus: new UpdatePlayingStatus(YnisonStateMapper.EncodeStatus(status, version))));
    }

    private static PlaybackStatus MeasureStatus(
        PlaybackStatus status,
        QueueItem item,
        long positionMs,
        long durationMs,
        long nowMs)
    {
        if (item.Type == ItemType.Infinite)
        {
            return status with { PositionMs = 0, DurationMs = 0, TimestampMs = nowMs };
        }

        var duration = durationMs > 0 ? durationMs : status.DurationMs;
        var position = Math.Max(0, positionMs);
        if (duration > 0)
        {
            position = Math.Min(position, duration);
        }

        return status with { PositionMs = position, DurationMs = duration, TimestampMs = nowMs };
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

    private static bool IsProgressExpected(PlaybackState state, PlaybackStatus status, QueueItem item, long nowMs)
    {
        if (status.DurationMs == 0 && item.Type != ItemType.Infinite)
        {
            return true;
        }

        var known = state.Status;
        if (known.Paused != status.Paused || known.DurationMs != status.DurationMs)
        {
            return false;
        }

        return Math.Abs(known.GetPositionMs(nowMs) - status.PositionMs) <= ProgressToleranceMs;
    }

    private static void Forget(Task task)
    {
        if (task.IsCompletedSuccessfully)
        {
            return;
        }

        _ = task.ContinueWith(
            static completed =>
            {
                _ = completed.Exception;
            },
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }
}
