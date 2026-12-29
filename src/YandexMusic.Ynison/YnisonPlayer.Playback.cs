using YandexMusic.Exceptions;

namespace YandexMusic.Ynison;

/// <summary>Playback reporting, navigation and full-state restoration of the player.</summary>
public partial class YnisonPlayer
{
    /// <summary>Reports the current playback position of the active device.</summary>
    /// <param name="positionMs">The position in milliseconds.</param>
    /// <param name="durationMs">The item duration in milliseconds, or <c>0</c> when unknown.</param>
    /// <param name="cancellationToken">A token to cancel the send.</param>
    public async Task ReportProgressAsync(long positionMs, long durationMs = 0, CancellationToken cancellationToken = default)
    {
        if (IsV2Active)
        {
            await ReportProgressV2Async(positionMs, durationMs, cancellationToken).ConfigureAwait(false);
            return;
        }

        PlaybackState? before;
        PutYnisonStateRequest? request = null;
        var shouldSend = false;
        lock (_sync)
        {
            var state = PlaybackState;
            if (!_isActive || _isLoading || state is null || state.CurrentItem is not { } item)
            {
                return;
            }

            var now = NowMs();
            var status = MeasureStatus(state.Status, item, positionMs, durationMs, now);
            if (positionMs > 0)
            {
                _errorCount = 0;
            }

            before = state;
            shouldSend = !IsProgressExpected(state, status, item, now);
            request = BuildStatusRequest(status);
        }

        PlaybackState? after;
        _ = Interlocked.Increment(ref _suppressHandler);
        try
        {
            ApplyOptimistic(request!, publish: false);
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

        if (shouldSend && IsStateSocketConnected)
        {
            try
            {
                await SendRequestRawAsync(request!, cancellationToken).ConfigureAwait(false);
            }
            catch (YandexMusicYnisonException)
            {
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
            }
        }
    }

    /// <summary>Reports that playback was paused on this device itself.</summary>
    /// <param name="positionMs">The position in milliseconds, or <see langword="null"/> to compute it.</param>
    /// <param name="cancellationToken">A token to cancel the send.</param>
    public Task ReportPausedAsync(long? positionMs = null, CancellationToken cancellationToken = default)
        => ReportPausedCoreAsync(paused: true, positionMs, cancellationToken);

    /// <summary>Reports that playback was resumed on this device itself.</summary>
    /// <param name="positionMs">The position in milliseconds, or <see langword="null"/> to compute it.</param>
    /// <param name="cancellationToken">A token to cancel the send.</param>
    public Task ReportPlayingAsync(long? positionMs = null, CancellationToken cancellationToken = default)
        => ReportPausedCoreAsync(paused: false, positionMs, cancellationToken);

    /// <summary>
    /// Reports that the current item played to its end. The next item is chosen respecting repeat,
    /// shuffle and wave recommendations; at the end of the queue playback pauses.
    /// </summary>
    /// <param name="item">
    /// The item that finished as returned by <see cref="PlayerHandler.Load"/>. When another item is
    /// already current the call does nothing; <see langword="null"/> means the current item.
    /// </param>
    /// <param name="cancellationToken">A token to cancel the send.</param>
    public Task ReportFinishedAsync(QueueItem? item = null, CancellationToken cancellationToken = default)
    {
        PlaybackState? state;
        lock (_sync)
        {
            state = PlaybackState;
            if (item is not null && !item.SameItem(state?.CurrentItem))
            {
                return Task.CompletedTask;
            }

            if (!_isActive || _isLoading || state is null || state.CurrentItem is null)
            {
                return Task.CompletedTask;
            }

            _errorCount = 0;
        }

        RaiseInternal(Finished, state!);
        return AdvanceAsync(isNatural: true, cancellationToken);
    }

    /// <summary>Reports a volume change made on this device itself.</summary>
    /// <param name="volume">The new volume in [0.0, 1.0].</param>
    /// <param name="cancellationToken">A token to cancel the send.</param>
    public async Task ReportVolumeAsync(double volume, CancellationToken cancellationToken = default)
    {
        if (IsV2Active)
        {
            await ReportVolumeV2Async(volume, cancellationToken).ConfigureAwait(false);
            return;
        }

        var clamped = Math.Clamp(volume, 0.0, 1.0);
        var steps = _device.VolumeSteps;
        var tolerance = steps > 0 ? 0.5 / steps : VolumePrecision;
        PutYnisonStateRequest request;
        lock (_sync)
        {
            if (Math.Abs(clamped - _volume) <= tolerance)
            {
                return;
            }

            _volume = clamped;
            var version = YnisonStateMapper.NewVersion(DeviceId);
            _volumeVersion = version;
            request = YnisonRequests.StampRequest(new PutYnisonStateRequest(
                UpdateVolumeInfo: new UpdateVolumeInfo(DeviceId, new DeviceVolume(clamped, version))));
        }

        bool active;
        lock (_sync)
        {
            active = _isActive;
        }

        Task task;
        if (active)
        {
            _ = Interlocked.Increment(ref _suppressHandler);
            try
            {
                task = SendAsync(request, cancellationToken);
            }
            finally
            {
                _ = Interlocked.Decrement(ref _suppressHandler);
            }
        }
        else if (IsStateSocketConnected)
        {
            task = base.SendAsync(request, cancellationToken);
        }
        else
        {
            ApplyOptimistic(request);
            InvokeSetVolume(clamped, force: true);
            return;
        }

        await task.ConfigureAwait(false);
        InvokeSetVolume(clamped, force: true);
    }

    /// <summary>Fills the current item's missing title and cover so remote controls can show them.</summary>
    /// <param name="item">The current item as returned by <see cref="PlayerHandler.Load"/>.</param>
    /// <param name="title">The title to fill when the queue has none.</param>
    /// <param name="coverUrl">The cover URL to fill when the queue has none.</param>
    /// <param name="cancellationToken">A token to cancel the send.</param>
    public async Task ReportTrackInfoAsync(
        QueueItem item,
        string title,
        string? coverUrl = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(title);

        Queue updated;
        PlaybackState state;
        lock (_sync)
        {
            var current = PlaybackState;
            if (!_isActive || current is null || current.CurrentItem is null || !current.CurrentItem.SameItem(item))
            {
                return;
            }

            updated = YnisonQueueOps.DescribeCurrent(current.Queue, title, coverUrl);
            if (ReferenceEquals(updated, current.Queue))
            {
                return;
            }

            state = current;
        }

        var status = FreezeStatus(state.Status, NowMs());
        await CommitQueueStateAsync(updated, status, reload: false, suppressHandler: false, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Reports that an item failed to play. The error is raised through <see cref="YnisonClient.Error"/>;
    /// the item is skipped, and after <see cref="PlayerSettings.MaxConsecutiveErrors"/> failures in
    /// a row playback stops.
    /// </summary>
    /// <param name="item">The item that failed as returned by <see cref="PlayerHandler.Load"/>.</param>
    /// <param name="error">The failure cause.</param>
    /// <param name="cancellationToken">A token to cancel the skip.</param>
    public Task ReportErrorAsync(QueueItem item, Exception error, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(error);

        RaiseError(new YandexMusicYnisonException($"Cannot play {item.Id}: {error.Message}", error));

        var stop = false;
        lock (_sync)
        {
            var state = PlaybackState;
            if (!_isActive || !item.SameItem(state?.CurrentItem))
            {
                return Task.CompletedTask;
            }

            _errorCount++;
            stop = _errorCount > _settings.MaxConsecutiveErrors;
        }

        if (stop)
        {
            CancelExtension(clearWaiting: true);
            FinishQueue(isStarved: false);
            if (_isActive)
            {
                StopHandler();
            }

            return Task.CompletedTask;
        }

        return AdvanceAsync(isNatural: false, cancellationToken);
    }


    private async Task ReportPausedCoreAsync(bool paused, long? positionMs, CancellationToken cancellationToken)
    {
        if (IsV2Active)
        {
            await ReportPausedV2Async(paused, positionMs, cancellationToken).ConfigureAwait(false);
            return;
        }

        PutYnisonStateRequest? request = null;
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
            var status = FreezeStatus(state.Status, now);
            if (positionMs is long position)
            {
                status = MeasureStatus(status, state.CurrentItem, position, status.DurationMs, now);
            }

            if (!paused && status.DurationMs > 0 && status.PositionMs >= status.DurationMs)
            {
                status = status with { PositionMs = 0 };
            }

            status = status with { Paused = paused, TimestampMs = now };
            if (paused)
            {
                CancelExtension(clearWaiting: false);
                _pendingAdvance = PendingAdvance.None;
            }

            request = BuildStatusRequest(status);
        }

        Task task;
        _ = Interlocked.Increment(ref _suppressHandler);
        try
        {
            task = SendAsync(request!, cancellationToken);
        }
        finally
        {
            _ = Interlocked.Decrement(ref _suppressHandler);
        }

        await task.ConfigureAwait(false);
    }

    private async Task AdvanceAsync(bool isNatural, CancellationToken cancellationToken)
    {
        Queue? nextQueue = null;
        PlaybackStatus? nextStatus = null;
        Queue? extensionQueue = null;
        var finish = false;
        var starved = false;
        lock (_sync)
        {
            var state = PlaybackState;
            if (!_isActive || state is null || state.CurrentItem is null)
            {
                return;
            }

            var queue = state.Queue;
            bool? paused = isNatural ? false : null;
            if (isNatural && queue.RepeatMode == RepeatMode.One)
            {
                nextQueue = queue;
                nextStatus = RestartStatus(state.Status, queue, paused, resetSpeed: false);
            }
            else
            {
                var neighbour = YnisonQueueOps.FindNeighbour(queue, 1, wrap: queue.RepeatMode == RepeatMode.All);
                if (neighbour is not null)
                {
                    nextQueue = YnisonQueueOps.Select(queue, neighbour.Value);
                }
                else if (queue.Wave is { Recommended.Count: > 0 })
                {
                    nextQueue = YnisonQueueOps.TakeRecommendation(queue);
                }
                else if (_playerOptions.QueueProvider is not null && queue.Wave is not null)
                {
                    _pendingAdvance = isNatural ? PendingAdvance.Natural : PendingAdvance.Next;
                    extensionQueue = queue;
                }
                else
                {
                    finish = true;
                    starved = queue.Wave is not null;
                }

                if (nextQueue is not null)
                {
                    nextStatus = RestartStatus(state.Status, nextQueue, paused, resetSpeed: false);
                }
            }
        }

        if (finish)
        {
            FinishQueue(isStarved: starved);
            return;
        }

        if (extensionQueue is not null)
        {
            EnsureExtension(extensionQueue);
            return;
        }

        if (nextQueue is not null && nextStatus is not null)
        {
            await CommitQueueStateAsync(nextQueue, nextStatus, reload: true, suppressHandler: false, cancellationToken)
                .ConfigureAwait(false);
        }
    }

    private async Task CommitQueueStateAsync(
        Queue queue,
        PlaybackStatus status,
        bool reload,
        bool suppressHandler,
        CancellationToken cancellationToken)
    {
        if (IsV2Active)
        {
            await CommitQueueStateV2Async(queue, status, reload, suppressHandler, cancellationToken)
                .ConfigureAwait(false);
            return;
        }

        PutYnisonStateRequest request;
        lock (_sync)
        {
            var state = PlaybackState;
            var rawStatus = YnisonStateMapper.EncodeStatus(status, YnisonStateMapper.NewVersion(DeviceId));
            var rawQueue = YnisonStateMapper.EncodeQueue(queue, DeviceId);
            var rawState = new PlayerState(
                rawStatus,
                rawQueue,
                state?.RawResponse?.PlayerState?.PlayerQueueInjectOptional);
            if (reload)
            {
                _reloadPending = true;
            }

            request = YnisonRequests.StampRequest(
                new PutYnisonStateRequest(UpdatePlayerState: new UpdatePlayerState(rawState)));
        }

        Task task;
        if (suppressHandler)
        {
            _ = Interlocked.Increment(ref _suppressHandler);
            try
            {
                task = SendAsync(request, cancellationToken);
            }
            finally
            {
                _ = Interlocked.Decrement(ref _suppressHandler);
            }
        }
        else
        {
            task = SendAsync(request, cancellationToken);
        }

        await task.ConfigureAwait(false);
    }
}
