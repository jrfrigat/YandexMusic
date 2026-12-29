namespace YandexMusic.Ynison;

/// <summary>
/// Convenience calculations over the protocol-independent playback models: the current item, the
/// active device, the playback order and the extrapolated progress.
/// </summary>
public static class YnisonHelpers
{
    /// <summary>Gets the item currently selected in the queue of the state.</summary>
    /// <param name="state">The playback state, or <see langword="null"/>.</param>
    /// <returns>The current item, or <see langword="null"/> when the queue is empty.</returns>
    public static QueueItem? GetCurrentPlayable(PlaybackState? state)
        => state?.CurrentItem;

    /// <summary>Gets the currently playing device of the state.</summary>
    /// <param name="state">The playback state, or <see langword="null"/>.</param>
    /// <returns>The active device, or <see langword="null"/> when none is active or it is not listed.</returns>
    public static PlaybackDevice? GetActiveDevice(PlaybackState? state)
        => state?.ActiveDevice;

    /// <summary>Gets the item indices of a queue in playback order.</summary>
    /// <param name="queue">The queue.</param>
    /// <returns>The shuffled order when shuffle is enabled and valid, otherwise the list order.</returns>
    public static IReadOnlyList<int> GetPlaybackOrder(Queue queue)
    {
        ArgumentNullException.ThrowIfNull(queue);
        return YnisonQueueOps.GetPlayOrder(queue);
    }

    /// <summary>
    /// Gets the item index that is <paramref name="delta"/> steps away from the current one in
    /// playback order. The queue's repeat-all mode wraps around at the ends.
    /// </summary>
    /// <param name="queue">The queue.</param>
    /// <param name="delta">The shift in playback order: 1 for next, -1 for previous.</param>
    /// <returns>The index in <see cref="Queue.Items"/>, or <see langword="null"/> at a boundary.</returns>
    public static int? GetNeighbourIndex(Queue queue, int delta)
    {
        ArgumentNullException.ThrowIfNull(queue);
        return YnisonQueueOps.FindNeighbour(queue, delta, queue.RepeatMode == RepeatMode.All);
    }

    /// <summary>Gets the current playback position extrapolated to now.</summary>
    /// <param name="status">The playback status.</param>
    /// <param name="nowMs">Unix time in milliseconds; defaults to the current clock.</param>
    /// <returns>The position in milliseconds, clamped to the duration.</returns>
    public static long GetCurrentProgressMs(PlaybackStatus status, long? nowMs = null)
    {
        ArgumentNullException.ThrowIfNull(status);
        return status.GetPositionMs(nowMs);
    }

    /// <summary>Gets the current item of a raw protocol state frame.</summary>
    /// <param name="state">The raw frame.</param>
    /// <returns>The raw current playable, or <see langword="null"/> when the queue is empty.</returns>
    public static Playable? GetCurrentPlayable(PutYnisonStateResponse state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var queue = state.PlayerState?.PlayerQueue;
        return queue is null ? null : YnisonQueueNavigation.GetCurrentPlayable(queue);
    }

    /// <summary>Gets the active device of a raw protocol state frame.</summary>
    /// <param name="state">The raw frame.</param>
    /// <returns>The active device, or <see langword="null"/> when none is active or it is not listed.</returns>
    public static Device? GetActiveDevice(PutYnisonStateResponse state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var activeId = state.ActiveDeviceIdOptional;
        if (string.IsNullOrEmpty(activeId))
        {
            return null;
        }

        return state.Devices.FirstOrDefault(device =>
            string.Equals(device.Info?.DeviceId, activeId, StringComparison.Ordinal));
    }

    /// <summary>Gets the current playback position of a raw status extrapolated to now.</summary>
    /// <param name="status">The raw playing status.</param>
    /// <param name="nowMs">Unix time in milliseconds; defaults to the current clock.</param>
    /// <returns>The position in milliseconds, clamped to the duration.</returns>
    public static long GetCurrentProgressMs(PlayingStatus status, long? nowMs = null)
    {
        ArgumentNullException.ThrowIfNull(status);

        var progress = status.ProgressMs;
        var timestamp = status.Version?.TimestampMs ?? 0;
        if (!status.Paused && timestamp > 0)
        {
            var now = nowMs ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var elapsed = Math.Max(0, now - timestamp);
            var speed = status.PlaybackSpeed > 0 ? status.PlaybackSpeed : 1.0;
            progress += (long)(elapsed * speed);
        }

        if (status.DurationMs > 0)
        {
            progress = Math.Min(progress, status.DurationMs);
        }

        return Math.Max(0, progress);
    }
}
