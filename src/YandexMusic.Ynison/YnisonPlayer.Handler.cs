using YandexMusic.Exceptions;

namespace YandexMusic.Ynison;

/// <summary>Drives the application's handler from state changes and lifecycle events.</summary>
public partial class YnisonPlayer
{
    /// <summary>Called after the base client updated the public snapshot.</summary>
    /// <param name="previous">The snapshot before the update.</param>
    /// <param name="next">The updated snapshot.</param>
    /// <param name="fromServer">Whether the update came from a server frame.</param>
    protected override void OnPlaybackStateApplied(PlaybackState? previous, PlaybackState next, bool fromServer)
    {
        HandlerPlan plan;
        bool wasActive;
        bool isActive;
        lock (_sync)
        {
            wasActive = _isActive;
            plan = BuildPlanLocked(previous, next, fromServer);
            isActive = _isActive;
        }

        plan.ActivationWaiter?.TrySetResult(true);
        plan.ReleaseWaiter?.TrySetResult(true);
        if (wasActive && !isActive)
        {
            ScheduleMuteEventsOnPassive();
        }

        if (plan.Stop)
        {
            StopHandler();
        }

        var loadItem = plan.LoadItem;
        if (plan.Load && loadItem is not null)
        {
            LoadHandler(loadItem, plan.LoadPositionMs, plan.LoadPaused, plan.LoadSpeed);
        }
        else if (!plan.Stop)
        {
            if (plan.Speed)
            {
                InvokeSpeed(plan.SpeedValue, plan.Sequence);
            }

            if (plan.Seek)
            {
                InvokeSeek(plan.SeekPositionMs, plan.Sequence);
            }

            if (plan.Pause)
            {
                InvokePause(plan.Sequence);
            }
            else if (plan.Play)
            {
                InvokePlay(plan.Sequence);
            }
        }

        if (plan.Volume is double volume)
        {
            InvokeSetVolume(volume, force: plan.ForceVolume);
        }
    }

    /// <summary>Stops playback when the session ends with a terminal server error.</summary>
    /// <param name="error">The terminal server error.</param>
    protected override void OnTerminalError(YandexMusicYnisonServerException error)
    {
        _ = error;
        StopForSessionEnd();
    }

    /// <inheritdoc />
    protected override void OnConnectionEnded() => StopForSessionEnd();

    private void StopForSessionEnd()
    {
        HandlerPlan? plan = null;
        TaskCompletionSource<bool>? activation;
        lock (_sync)
        {
            activation = _activationWaiter;
            _activationWaiter = null;
            if (_isActive)
            {
                plan = new HandlerPlan();
                DeactivateLocked(plan);
            }
        }

        activation?.TrySetResult(false);
        if (plan is not null)
        {
            plan.ReleaseWaiter?.TrySetResult(true);
            StopHandler();
        }
    }

    /// <inheritdoc />
    public override async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 1)
        {
            return;
        }

        GC.SuppressFinalize(this);
        bool wasActive;
        TaskCompletionSource<bool>? activation;
        TaskCompletionSource<bool>? release;
        lock (_sync)
        {
            wasActive = _isActive;
            _isActive = false;
            _loadedItem = null;
            _loadedIndex = -1;
            _isLoading = false;
            _reloadPending = false;
            activation = _activationWaiter;
            _activationWaiter = null;
            release = _releaseWaiter;
            _releaseWaiter = null;
            CancelExtensionLocked(clearWaiting: true);
        }

        activation?.TrySetResult(false);
        release?.TrySetResult(false);
        if (wasActive)
        {
            StopHandler();
        }

        await base.DisposeAsync().ConfigureAwait(false);
    }

    private HandlerPlan BuildPlanLocked(PlaybackState? previous, PlaybackState next, bool fromServer)
    {
        var plan = new HandlerPlan();
        var canPlay = _device.CanBePlayer && _device.ConnectionType != ConnectionType.Spectator;
        var isOwn = string.Equals(next.ActiveDeviceId, DeviceId, StringComparison.Ordinal);

        if (fromServer)
        {
            if (isOwn && canPlay)
            {
                if (!_isActive)
                {
                    ActivateLocked(plan, next);
                }
            }
            else if (!isOwn && _isActive)
            {
                DeactivateLocked(plan);
            }

            var device = next.GetDevice(DeviceId);
            if (device is not null && Math.Abs(device.Volume - _volume) > VolumePrecision)
            {
                _volume = device.Volume;
                plan.Volume = _volume;
                plan.ForceVolume = false;
            }

            var rawDevice = next.RawResponse?.Devices?.FirstOrDefault(candidate =>
                string.Equals(candidate.Info?.DeviceId, DeviceId, StringComparison.Ordinal));
            if (rawDevice?.VolumeInfo?.Version is { } rawVersion)
            {
                _volumeVersion = rawVersion;
            }

            if (_isActive && !plan.Stop && !plan.Load)
            {
                ApplySnapshotLocked(plan, previous, next);
            }
        }
        else if (_isActive && Volatile.Read(ref _suppressHandler) == 0 && !plan.Stop && !plan.Load)
        {
            ApplySnapshotLocked(plan, previous, next);
        }

        if (plan.Pause)
        {
            CancelExtensionLocked(clearWaiting: false);
            _pendingAdvance = PendingAdvance.None;
        }

        return plan;
    }

    private void ActivateLocked(HandlerPlan plan, PlaybackState next)
    {
        _isActive = true;
        _errorCount = 0;
        plan.ActivationWaiter = _activationWaiter;
        _activationWaiter = null;
        plan.ForceVolume = true;
        plan.Volume = _volume;
        if (next.CurrentItem is { } item)
        {
            BeginLoadLocked(plan, item, next);
        }
    }

    private void DeactivateLocked(HandlerPlan plan)
    {
        _isActive = false;
        _loadedItem = null;
        _loadedIndex = -1;
        _isLoading = false;
        _errorCount = 0;
        _reloadPending = false;
        CancelExtensionLocked(clearWaiting: true);
        _pendingAdvance = PendingAdvance.None;
        _starvedAtMs = null;
        plan.Stop = true;
        plan.ReleaseWaiter = _releaseWaiter;
        _releaseWaiter = null;
    }

    private void ApplySnapshotLocked(HandlerPlan plan, PlaybackState? previous, PlaybackState next)
    {
        var current = next.CurrentItem;
        if (current is null)
        {
            if (_loadedItem is not null)
            {
                _loadedItem = null;
                _loadedIndex = -1;
                _isLoading = false;
                _reloadPending = false;
                plan.Stop = true;
            }

            return;
        }

        var isSame = current.SameItem(_loadedItem) && _loadedIndex == next.Queue.CurrentIndex;
        if (!_reloadPending && isSame && _loadedItem is not null)
        {
            ComputeStatusDiffLocked(plan, previous, next);
            return;
        }

        BeginLoadLocked(plan, current, next);
    }

    private void BeginLoadLocked(HandlerPlan plan, QueueItem item, PlaybackState next)
    {
        var now = NowMs();
        plan.Load = true;
        plan.LoadItem = item;
        plan.LoadPositionMs = next.Status.GetPositionMs(now);
        plan.LoadPaused = next.Status.Paused;
        plan.LoadSpeed = next.Status.Speed;
        _loadedItem = item;
        _loadedIndex = next.Queue.CurrentIndex;
        _reloadPending = false;
        _isLoading = true;
    }

    private void ComputeStatusDiffLocked(HandlerPlan plan, PlaybackState? previous, PlaybackState next)
    {
        var now = NowMs();
        var previousStatus = previous?.Status ?? next.Status;
        plan.Sequence = _handlerSequence;

        if (Math.Abs(next.Status.Speed - _handlerSpeed) > 1e-9)
        {
            plan.Speed = true;
            plan.SpeedValue = next.Status.Speed;
            _handlerSpeed = plan.SpeedValue;
        }

        var position = next.Status.GetPositionMs(now);
        var drift = Math.Abs(position - previousStatus.GetPositionMs(now));
        var sameMode = previousStatus.Paused == next.Status.Paused
            && Math.Abs(previousStatus.Speed - next.Status.Speed) < 1e-9;
        var tolerance = sameMode ? SeekToleranceMs : ProgressToleranceMs;
        if (drift > tolerance)
        {
            plan.Seek = true;
            plan.SeekPositionMs = position;
        }

        if (next.Status.Paused && !previousStatus.Paused)
        {
            plan.Pause = true;
        }
        else if (!next.Status.Paused && previousStatus.Paused)
        {
            plan.Play = true;
        }
    }

    private void LoadHandler(QueueItem item, long positionMs, bool paused, double speed)
    {
        long sequence;
        lock (_sync)
        {
            sequence = ++_handlerSequence;
            _isLoading = true;
            _loadedItem = item;
            _reloadPending = false;
        }

        Exception? loadFailure = null;
        Exception? speedFailure = null;
        lock (_handlerGate)
        {
            lock (_sync)
            {
                if (sequence != _handlerSequence)
                {
                    return;
                }
            }

            try
            {
                _handler.Load(item, positionMs, paused);
            }
            catch (Exception ex)
            {
                loadFailure = ex;
            }

            if (loadFailure is null)
            {
                try
                {
                    if (Math.Abs(speed - _handlerSpeed) > 1e-9)
                    {
                        _handlerSpeed = speed;
                        _handler.SetSpeed(speed);
                    }
                }
                catch (Exception ex)
                {
                    speedFailure = ex;
                }
            }

            lock (_sync)
            {
                if (sequence == _handlerSequence)
                {
                    _isLoading = false;
                }
            }
        }

        if (loadFailure is not null)
        {
            _ = ReportErrorAsync(item, loadFailure);
            return;
        }

        if (speedFailure is not null)
        {
            RaiseError(new YandexMusicYnisonException(
                $"The player handler failed during set_speed: {speedFailure.Message}",
                speedFailure));
        }

        MaybeStartPrefetchExtension();
    }

    private void StopHandler()
    {
        lock (_sync)
        {
            _ = ++_handlerSequence;
            _isLoading = false;
            _loadedItem = null;
            _loadedIndex = -1;
            _reloadPending = false;
        }

        InvokeHandlerCore("stop", handler => handler.Stop(), sequence: null);
    }

    private void InvokePlay(long sequence)
        => InvokeHandlerCore("play", handler => handler.Play(), sequence);

    private void InvokePause(long sequence)
        => InvokeHandlerCore("pause", handler => handler.Pause(), sequence);

    private void InvokeSeek(long positionMs, long sequence)
        => InvokeHandlerCore("seek", handler => handler.Seek(positionMs), sequence);

    private void InvokeSpeed(double speed, long sequence)
        => InvokeHandlerCore("set_speed", handler => handler.SetSpeed(speed), sequence);

    private void InvokeSetVolume(double volume, bool force)
    {
        lock (_sync)
        {
            if (!force && !double.IsNaN(_handlerVolume) && Math.Abs(volume - _handlerVolume) <= VolumePrecision)
            {
                return;
            }

            _handlerVolume = volume;
        }

        InvokeHandlerCore("set_volume", handler => handler.SetVolume(volume), sequence: null);
    }

    private void InvokeHandlerCore(string kind, Action<PlayerHandler> invoke, long? sequence)
    {
        Exception? failure = null;
        lock (_handlerGate)
        {
            if (sequence is long expected)
            {
                lock (_sync)
                {
                    if (expected != _handlerSequence)
                    {
                        return;
                    }
                }
            }

            try
            {
                invoke(_handler);
            }
            catch (Exception ex)
            {
                failure = ex;
            }
        }

        if (failure is not null)
        {
            RaiseError(new YandexMusicYnisonException(
                $"The player handler failed during {kind}: {failure.Message}",
                failure));
        }
    }

    private enum PendingAdvance
    {
        None = 0,
        Natural = 1,
        Next = 2,
    }

    private sealed class HandlerPlan
    {
        public bool Stop { get; set; }

        public bool Load { get; set; }

        public QueueItem? LoadItem { get; set; }

        public long LoadPositionMs { get; set; }

        public bool LoadPaused { get; set; }

        public double LoadSpeed { get; set; } = 1.0;

        public bool Play { get; set; }

        public bool Pause { get; set; }

        public bool Seek { get; set; }

        public long SeekPositionMs { get; set; }

        public bool Speed { get; set; }

        public double SpeedValue { get; set; }

        public long Sequence { get; set; }

        public double? Volume { get; set; }

        public bool ForceVolume { get; set; }

        public TaskCompletionSource<bool>? ActivationWaiter { get; set; }

        public TaskCompletionSource<bool>? ReleaseWaiter { get; set; }
    }
}

