using YandexMusic.Exceptions;

namespace YandexMusic.Ynison;

/// <summary>
/// Queue and playback commands of <see cref="YnisonClient"/>.
/// </summary>
public partial class YnisonClient
{
    /// <inheritdoc />
    public async Task PlayAsync(CancellationToken cancellationToken = default)
        => await SetPausedCoreAsync(paused: false, cancellationToken).ConfigureAwait(false);

    /// <inheritdoc />
    public async Task PauseAsync(CancellationToken cancellationToken = default)
        => await SetPausedCoreAsync(paused: true, cancellationToken).ConfigureAwait(false);

    /// <inheritdoc />
    public Task ResumeAsync(CancellationToken cancellationToken = default) => PlayAsync(cancellationToken);

    /// <inheritdoc />
    public Task PreviousTrackAsync(bool force, CancellationToken cancellationToken = default)
    {
        if (IsV2Active)
        {
            return SendV2PlayerCommandAsync(
                YnisonV2CommandCodec.CreatePrevious(force),
                null,
                cancellationToken);
        }

        if (!force)
        {
            return PreviousWithoutForceAsync(cancellationToken);
        }

        return StepTrackAsync(delta: -1, cancellationToken);
    }

    /// <inheritdoc />
    public async Task SeekAsync(long positionMs, CancellationToken cancellationToken = default)
    {
        var state = RequirePublicState();
        if (state.CurrentItem is null)
        {
            throw new YandexMusicYnisonQueueBoundaryException("The queue is empty.");
        }

        var position = Math.Max(0, positionMs);
        if (state.Status.DurationMs > 0)
        {
            position = Math.Min(position, state.Status.DurationMs);
        }

        if (IsV2Active)
        {
            await SendV2PlayerCommandAsync(
                YnisonV2CommandCodec.CreateSeek(position),
                null,
                cancellationToken).ConfigureAwait(false);
            return;
        }

        var now = NowMs();
        var status = state.Status with { PositionMs = position, TimestampMs = now };
        await SendStatusAsync(status, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task SetSpeedAsync(double speed, CancellationToken cancellationToken = default)
    {
        if (!double.IsFinite(speed) || speed <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(speed), speed, "Playback speed must be a finite number greater than zero.");
        }

        var state = RequirePublicState();
        if (state.CurrentItem is null)
        {
            throw new YandexMusicYnisonQueueBoundaryException("The queue is empty.");
        }

        if (IsV2Active)
        {
            await SendV2PlayerCommandAsync(
                YnisonV2CommandCodec.CreateSetSpeed(speed),
                null,
                cancellationToken).ConfigureAwait(false);
            return;
        }

        var now = NowMs();
        var status = state.Status with
        {
            PositionMs = state.Status.GetPositionMs(now),
            TimestampMs = now,
            Speed = speed,
        };
        await SendStatusAsync(status, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task PlayIndexAsync(int index, Queue? expected = null, CancellationToken cancellationToken = default)
    {
        var state = RequirePublicState();
        if (IsV2Active)
        {
            CheckExpectedV2(state.Queue, expected);
            YnisonQueueOps.RequireIndex(state.Queue, index);
            await SendV2PlayerCommandAsync(
                YnisonV2CommandCodec.CreatePlayIndex(index),
                null,
                cancellationToken).ConfigureAwait(false);
            return;
        }

        CheckExpected(state.Queue, expected);
        var queue = YnisonQueueOps.Select(state.Queue, index);
        var status = RestartStatus(state.Status, queue, paused: false, resetSpeed: false);
        await SendPlayerStateAsync(state, queue, status, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task SetRepeatAsync(RepeatMode repeatMode, CancellationToken cancellationToken = default)
    {
        var state = RequirePublicState();
        if (IsV2Active)
        {
            await SendV2PlayerCommandAsync(
                YnisonV2CommandCodec.CreateSetRepeat(repeatMode),
                null,
                cancellationToken).ConfigureAwait(false);
            return;
        }

        var queue = state.Queue with { RepeatMode = repeatMode };
        var status = FreezeStatus(state.Status, NowMs());
        await SendPlayerStateAsync(state, queue, status, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task SetShuffleAsync(bool enabled, CancellationToken cancellationToken = default)
    {
        var state = RequirePublicState();
        if (IsV2Active)
        {
            await SendV2PlayerCommandAsync(
                YnisonV2CommandCodec.CreateSetShuffle(enabled),
                null,
                cancellationToken).ConfigureAwait(false);
            return;
        }

        var queue = YnisonQueueOps.SetShuffle(state.Queue, enabled);
        var status = FreezeStatus(state.Status, NowMs());
        await SendPlayerStateAsync(state, queue, status, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task AddTracksAsync(
        IEnumerable<QueueItem> tracks,
        int? at = null,
        Queue? expected = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(tracks);
        var state = RequirePublicState();
        if (IsV2Active)
        {
            CheckExpectedV2(state.Queue, expected);
            var list = tracks.ToList();
            await SendV2PlayerCommandAsync(
                YnisonV2CommandCodec.CreateAddTracks(list, at, state.Queue.Source),
                null,
                cancellationToken).ConfigureAwait(false);
            return;
        }

        CheckExpected(state.Queue, expected);
        var batchId = Guid.NewGuid().ToString("N");
        var prepared = tracks.Select(item =>
        {
            var withSource = item.WithSource(state.Queue.Source);
            return withSource.BatchId is null ? withSource with { BatchId = batchId } : withSource;
        }).ToList();

        var wasEmpty = state.CurrentItem is null && prepared.Count > 0;
        var queue = YnisonQueueOps.Insert(state.Queue, prepared, at);
        var now = NowMs();
        var status = wasEmpty ? RestartStatus(state.Status, queue, paused: null, resetSpeed: false) : FreezeStatus(state.Status, now);
        await SendPlayerStateAsync(state, queue, status, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task RemoveItemsAsync(
        IEnumerable<int> indices,
        Queue? expected = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(indices);
        var state = RequirePublicState();
        var indexList = indices.ToList();
        if (IsV2Active)
        {
            CheckExpectedV2(state.Queue, expected);
            await SendV2PlayerCommandAsync(
                YnisonV2CommandCodec.CreateRemove(indexList),
                null,
                cancellationToken).ConfigureAwait(false);
            return;
        }

        CheckExpected(state.Queue, expected);
        var queue = YnisonQueueOps.Remove(state.Queue, indexList);
        var now = NowMs();
        var isReload = indexList.Contains(state.Queue.CurrentIndex);
        var paused = queue.CurrentItem is null ? true : (bool?)null;
        var status = isReload
            ? RestartStatus(state.Status, queue, paused, resetSpeed: false)
            : FreezeStatus(state.Status, now);
        await SendPlayerStateAsync(state, queue, status, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task MoveItemAsync(
        int fromIndex,
        int toIndex,
        Queue? expected = null,
        CancellationToken cancellationToken = default)
    {
        var state = RequirePublicState();
        if (IsV2Active)
        {
            CheckExpectedV2(state.Queue, expected);
            await SendV2PlayerCommandAsync(
                YnisonV2CommandCodec.CreateMove(fromIndex, toIndex),
                null,
                cancellationToken).ConfigureAwait(false);
            return;
        }

        CheckExpected(state.Queue, expected);
        var queue = YnisonQueueOps.Move(state.Queue, fromIndex, toIndex);
        var status = FreezeStatus(state.Status, NowMs());
        await SendPlayerStateAsync(state, queue, status, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task PlayQueueAsync(
        Queue queue,
        long positionMs = 0,
        bool paused = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(queue);
        var state = RequirePublicState();
        _ = Interlocked.Increment(ref _buildNumber);

        if (IsV2Active
            && (!CanPlayLocally || !string.Equals(state.ActiveDeviceId, DeviceId, StringComparison.Ordinal)))
        {
            throw new YandexMusicYnisonUnsupportedException(
                "Protocol v2 does not support replacing another device's queue directly.");
        }

        var normalized = YnisonQueueOps.Normalize(queue);
        if (normalized.CurrentItem is null)
        {
            throw new YandexMusicYnisonQueueBoundaryException("The queue has no items to play.");
        }

        var status = RestartStatus(state.Status, normalized, paused, resetSpeed: true) with
        {
            PositionMs = Math.Max(0, positionMs),
        };
        if (IsV2Active)
        {
            await ApplyV2LocalStateAndReportAsync(
                state with { Queue = normalized, Status = status },
                V2ReportKind.State,
                fromServer: false,
                cancellationToken: cancellationToken).ConfigureAwait(false);
            return;
        }

        await SendPlayerStateAsync(state, normalized, status, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task StartAsync(Source source, StartOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (IsV2Active)
        {
            var v2State = RequirePublicState();
            if (!CanPlayLocally || !string.Equals(v2State.ActiveDeviceId, DeviceId, StringComparison.Ordinal))
            {
                var command = YnisonV2CommandCodec.CreateStart(source, options);
                await SendV2PlayerCommandAsync(command, null, cancellationToken).ConfigureAwait(false);
                return;
            }
        }

        var provider = _options.QueueProvider
            ?? throw new YandexMusicYnisonUnsupportedException("Starting a source requires a configured queue provider.");

        var state = RequirePublicState();
        var buildNumber = Interlocked.Increment(ref _buildNumber);
        var activeBefore = state.ActiveDeviceId;
        var queueBefore = state.Queue;

        var built = await provider.BuildAsync(source, options ?? new StartOptions(), cancellationToken).ConfigureAwait(false);

        if (Interlocked.Read(ref _buildNumber) != buildNumber)
        {
            throw new YandexMusicYnisonConflictException("The start was superseded by another queue start while building.");
        }

        var current = RequirePublicState();
        if (current.ActiveDeviceId != activeBefore
            && !string.IsNullOrEmpty(current.ActiveDeviceId)
            && current.ActiveDeviceId != DeviceId)
        {
            throw new YandexMusicYnisonConflictException("The active device changed while the queue was being built.");
        }

        if (queueBefore.Version.Id != current.Queue.Version.Id
            && !string.IsNullOrEmpty(current.Queue.Version.DeviceId)
            && current.Queue.Version.DeviceId != DeviceId)
        {
            throw new YandexMusicYnisonConflictException("Another device replaced the queue while this one was being built.");
        }

        var startOptions = options ?? new StartOptions();
        var queue = built.Source is null ? built with { Source = source } : built;
        if (startOptions.RepeatMode != RepeatMode.None && startOptions.RepeatMode != RepeatMode.Unspecified)
        {
            queue = queue with { RepeatMode = startOptions.RepeatMode };
        }

        if (startOptions.Shuffle && !queue.IsShuffled)
        {
            queue = YnisonQueueOps.SetShuffle(queue, enabled: true);
        }

        var positionMs = queue.IsStartReplaced ? 0 : startOptions.PositionMs;
        await PlayQueueAsync(queue, positionMs, paused: false, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task TransferToAsync(string deviceId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceId);
        var state = RequirePublicState();

        if (string.Equals(deviceId, DeviceId, StringComparison.Ordinal))
        {
            await SetActiveDeviceAsync(deviceId, cancellationToken).ConfigureAwait(false);
            return;
        }

        var device = state.GetDevice(deviceId);
        if (device is null || device.IsOffline)
        {
            throw new YandexMusicYnisonException($"Device {deviceId} is not connected to Ynison.");
        }

        if (!device.CanBePlayer)
        {
            throw new YandexMusicYnisonUnsupportedException($"Device {device.Title} cannot play sound.");
        }

        await SetActiveDeviceAsync(deviceId, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task SetVolumeAsync(double volume, CancellationToken cancellationToken = default)
    {
        var state = RequirePublicState();
        var target = state.ActiveDeviceId;
        if (string.IsNullOrEmpty(target) || string.Equals(target, DeviceId, StringComparison.Ordinal))
        {
            throw new YandexMusicYnisonNoActiveDeviceException(
                "There is no active device to change volume on; pass a target device explicitly.");
        }

        await SetVolumeAsync(target, volume, cancellationToken).ConfigureAwait(false);
    }

    private async Task SetPausedCoreAsync(bool paused, CancellationToken cancellationToken)
    {
        var state = RequirePublicState();
        if (IsV2Active)
        {
            await SendV2PlayerCommandAsync(
                paused ? YnisonV2CommandCodec.CreatePause() : YnisonV2CommandCodec.CreatePlay(),
                null,
                cancellationToken).ConfigureAwait(false);
            return;
        }

        RequireActiveDevice(state);
        var now = NowMs();
        var position = state.Status.GetPositionMs(now);
        if (!paused && state.Status.DurationMs > 0 && position >= state.Status.DurationMs)
        {
            position = 0;
        }

        var status = state.Status with { PositionMs = position, TimestampMs = now, Paused = paused };
        await SendStatusAsync(status, cancellationToken).ConfigureAwait(false);
    }

    private async Task PreviousWithoutForceAsync(CancellationToken cancellationToken)
    {
        var state = RequirePublicState();
        if (state.CurrentItem is null)
        {
            throw new YandexMusicYnisonQueueBoundaryException("The queue is empty.");
        }

        var previous = YnisonQueueOps.FindNeighbour(state.Queue, -1, state.Queue.RepeatMode == RepeatMode.All);
        var progress = state.Status.GetPositionMs(NowMs());
        var threshold = (_options.PlayerSettings ?? new PlayerSettings()).PreviousThresholdMs;
        if (previous is null || progress > threshold)
        {
            await SeekAsync(0, cancellationToken).ConfigureAwait(false);
            return;
        }

        var queue = YnisonQueueOps.Select(state.Queue, previous.Value);
        var status = RestartStatus(state.Status, queue, paused: null, resetSpeed: false);
        await SendPlayerStateAsync(state, queue, status, cancellationToken).ConfigureAwait(false);
    }

    private async Task StepTrackAsync(int delta, CancellationToken cancellationToken)
    {
        var state = RequirePublicState();
        if (IsV2Active)
        {
            await SendV2PlayerCommandAsync(
                delta > 0
                    ? YnisonV2CommandCodec.CreateNext()
                    : YnisonV2CommandCodec.CreatePrevious(force: true),
                null,
                cancellationToken).ConfigureAwait(false);
            return;
        }

        if (state.CurrentItem is null)
        {
            throw new YandexMusicYnisonQueueBoundaryException("The queue is empty.");
        }

        var queue = state.Queue;
        var neighbour = YnisonQueueOps.FindNeighbour(queue, delta, queue.RepeatMode == RepeatMode.All);
        if (neighbour is not null)
        {
            queue = YnisonQueueOps.Select(queue, neighbour.Value);
        }
        else if (delta > 0 && queue.Wave is { Recommended.Count: > 0 })
        {
            queue = YnisonQueueOps.TakeRecommendation(queue);
        }
        else
        {
            throw new YandexMusicYnisonQueueBoundaryException(
                $"Cannot move {delta:+0;-0} from track {queue.CurrentIndex} in a queue of {queue.Items.Count} items.");
        }

        var status = RestartStatus(state.Status, queue, paused: null, resetSpeed: false);
        await SendPlayerStateAsync(state, queue, status, cancellationToken).ConfigureAwait(false);
    }

}
