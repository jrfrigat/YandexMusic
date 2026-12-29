namespace YandexMusicTerminal.Playback;

/// <summary>
/// The playback "brain": owns the queue and the current track, drives the <see cref="IAudioPlayer"/>,
/// auto-advances when a track ends, and exposes simple transport controls. The UI talks only to this
/// — it never touches an <see cref="IAudioPlayer"/> directly — so adding shuffle, repeat, gapless or a
/// different sink later changes nothing above this class.
///
/// Commands arrive from two threads: the UI loop, and the audio backend signalling that a track
/// ended. Every queue change therefore runs under <see cref="_gate"/>, and the queue itself is an
/// immutable snapshot swapped by reference so readers never observe a half-applied change.
/// </summary>
public sealed class PlaybackController : IAsyncDisposable
{
    private readonly IAudioPlayer _player;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private QueueSnapshot _queue = QueueSnapshot.Empty;
    private PlaybackItem? _leftReported;
    private bool _shuffle;
    private QueueRepeatMode _repeatMode;

    /// <summary>Creates a controller over the given audio player.</summary>
    /// <param name="player">The audio sink to drive.</param>
    public PlaybackController(IAudioPlayer player)
    {
        ArgumentNullException.ThrowIfNull(player);
        _player = player;
        _player.StateChanged += OnPlayerStateChanged;
    }

    /// <summary>Raised when the current track or playback state changes; the UI re-renders on this.</summary>
    public event Action? Changed;

    /// <summary>Raised when a track starts playing (also on repeats and re-queues); used by play reporting.</summary>
    public event Action<PlaybackItem>? TrackStarted;

    /// <summary>Raised when the current track stops being the current one. The flag tells natural end from a user skip.</summary>
    public event Action<PlaybackItem, bool>? TrackLeft;

    /// <summary>
    /// Raised when the automatic advance to the next track fails (a dropped connection while fetching
    /// the next radio batch, an unresolvable stream). Playback has stopped by the time it fires; the
    /// UI subscribes to say why instead of leaving the player silently dead.
    /// </summary>
    public event Action<Exception>? Failed;

    /// <summary>
    /// When set, is called as the queue is about to run dry to fetch more tracks — this is how radio
    /// queues (the wave, similar tracks) keep playing forever.
    /// </summary>
    public Func<CancellationToken, Task<IReadOnlyList<PlaybackItem>>>? Continuation { get; set; }

    /// <summary>The track currently loaded, or <see langword="null"/> when the queue is empty.</summary>
    public PlaybackItem? Current => Volatile.Read(ref _queue).Current;

    /// <summary>The position of the current track within the queue (1-based), or 0 when empty.</summary>
    public int QueuePosition => Volatile.Read(ref _queue).Index + 1;

    /// <summary>The number of tracks in the queue.</summary>
    public int QueueLength => Volatile.Read(ref _queue).Items.Count;

    /// <summary>Whether shuffle is on for the current queue.</summary>
    public bool IsShuffled => Volatile.Read(ref _queue).Order is not null;

    /// <summary>The repeat mode of the queue.</summary>
    public QueueRepeatMode RepeatMode => Volatile.Read(ref _queue).RepeatMode;

    /// <summary>The current playback state.</summary>
    public PlaybackState State => _player.State;

    /// <summary>The current playback position.</summary>
    public TimeSpan Position => _player.Position;

    /// <summary>The duration of the current track.</summary>
    public TimeSpan Duration => _player.Duration;

    /// <summary>The output volume (0–100).</summary>
    public int Volume => _player.Volume;

    /// <summary>Whether real audio is being produced (vs a silent simulation).</summary>
    public bool ProducesSound => _player.ProducesSound;

    /// <summary>Replaces the queue and starts playing from <paramref name="startIndex"/>.</summary>
    /// <param name="items">The tracks to enqueue.</param>
    /// <param name="startIndex">The index to start from.</param>
    /// <param name="continuation">Fetches more tracks when the queue runs dry, when set.</param>
    /// <param name="cancellationToken">A token to cancel loading.</param>
    public async Task PlayAsync(
        IEnumerable<PlaybackItem> items,
        int startIndex = 0,
        Func<CancellationToken, Task<IReadOnlyList<PlaybackItem>>>? continuation = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(items);
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            RaiseTrackLeft(endedNaturally: false);
            var tracks = items.ToList();
            Continuation = continuation;
            var index = tracks.Count == 0 ? -1 : Math.Clamp(startIndex, 0, tracks.Count - 1);
            var order = _shuffle && index >= 0 ? BuildShuffleOrder(tracks.Count, index) : null;
            _queue = new QueueSnapshot(tracks, index, order, _repeatMode);
            if (index < 0)
            {
                _player.Stop();
                Changed?.Invoke();
                return;
            }

            await LoadAndPlayCurrentAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _ = _gate.Release();
        }
    }

    /// <summary>Toggles between playing and paused.</summary>
    public void TogglePause()
    {
        switch (_player.State)
        {
            case PlaybackState.Playing:
                _player.Pause();
                break;
            case PlaybackState.Paused:
                _player.Resume();
                break;
            case PlaybackState.Stopped or PlaybackState.Ended or PlaybackState.Idle when Current is not null:
                _player.Play();
                break;
        }

        Changed?.Invoke();
    }

    /// <summary>Switches shuffle on or off; the current track stays first in the new order.</summary>
    /// <param name="cancellationToken">A token to cancel the wait for a running queue change.</param>
    public async Task ToggleShuffleAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            _shuffle = !_shuffle;
            var queue = Volatile.Read(ref _queue);
            var order = _shuffle && queue.Items.Count > 0
                ? BuildShuffleOrder(queue.Items.Count, queue.Index)
                : null;
            Volatile.Write(ref _queue, queue with { Order = order });
        }
        finally
        {
            _ = _gate.Release();
        }

        Changed?.Invoke();
    }

    /// <summary>Cycles the repeat mode: off, whole queue, current track.</summary>
    /// <param name="cancellationToken">A token to cancel the wait for a running queue change.</param>
    public async Task CycleRepeatAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            _repeatMode = _repeatMode switch
            {
                QueueRepeatMode.None => QueueRepeatMode.All,
                QueueRepeatMode.All => QueueRepeatMode.One,
                _ => QueueRepeatMode.None,
            };
            var queue = Volatile.Read(ref _queue);
            Volatile.Write(ref _queue, queue with { RepeatMode = _repeatMode });
        }
        finally
        {
            _ = _gate.Release();
        }

        Changed?.Invoke();
    }

    /// <summary>Seeks relative to the current position, clamped to the track bounds.</summary>
    /// <param name="delta">The amount to move forward (positive) or backward (negative).</param>
    public void SeekBy(TimeSpan delta)
    {
        var target = Position + delta;
        if (target < TimeSpan.Zero)
        {
            target = TimeSpan.Zero;
        }

        var duration = Duration;
        if (duration > TimeSpan.Zero && target > duration)
        {
            target = duration;
        }

        _player.Seek(target);
        Changed?.Invoke();
    }

    /// <summary>Skips to the next track, fetching a radio continuation when the queue runs dry.</summary>
    /// <param name="cancellationToken">A token to cancel loading.</param>
    public Task NextAsync(CancellationToken cancellationToken = default) => AdvanceAsync(endedNaturally: false, cancellationToken);

    /// <summary>Returns to the previous track in playback order, if any.</summary>
    /// <param name="cancellationToken">A token to cancel loading.</param>
    public async Task PreviousAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var queue = Volatile.Read(ref _queue);
            if (queue.Current is null)
            {
                return;
            }

            var order = queue.PlayOrder;
            var position = IndexOf(order, queue.Index);
            if (position < 0)
            {
                return;
            }

            int target;
            if (position > 0)
            {
                target = order[position - 1];
            }
            else if (queue.RepeatMode == QueueRepeatMode.All && order.Count > 0)
            {
                target = order[order.Count - 1];
            }
            else
            {
                return;
            }

            RaiseTrackLeft(endedNaturally: false);
            Volatile.Write(ref _queue, queue with { Index = target });
            await LoadAndPlayCurrentAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _ = _gate.Release();
        }
    }

    /// <summary>Adjusts the volume by <paramref name="delta"/> (clamped to 0–100).</summary>
    /// <param name="delta">The amount to add to the volume.</param>
    public void AdjustVolume(int delta)
    {
        _player.Volume = Math.Clamp(_player.Volume + delta, 0, 100);
        Changed?.Invoke();
    }

    /// <summary>Stops playback, leaving the queue and the current track in place.</summary>
    /// <param name="cancellationToken">A token to cancel the wait for a command already running.</param>
    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            RaiseTrackLeft(endedNaturally: false);
            _player.Stop();
            Changed?.Invoke();
        }
        finally
        {
            _ = _gate.Release();
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        _player.StateChanged -= OnPlayerStateChanged;
        await _player.DisposeAsync().ConfigureAwait(false);
        _gate.Dispose();
    }

    private async Task AdvanceAsync(bool endedNaturally, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var queue = Volatile.Read(ref _queue);
            if (queue.Current is null)
            {
                _player.Stop();
                Changed?.Invoke();
                return;
            }

            if (endedNaturally && queue.RepeatMode == QueueRepeatMode.One)
            {
                RaiseTrackLeft(endedNaturally: true);
                await LoadAndPlayCurrentAsync(cancellationToken).ConfigureAwait(false);
                return;
            }

            if (queue.TryGetNext(out var next))
            {
                RaiseTrackLeft(endedNaturally);
                Volatile.Write(ref _queue, queue with { Index = next });
                await LoadAndPlayCurrentAsync(cancellationToken).ConfigureAwait(false);
                return;
            }

            if (queue.RepeatMode == QueueRepeatMode.All && queue.Items.Count > 0)
            {
                RaiseTrackLeft(endedNaturally);
                Volatile.Write(ref _queue, queue with { Index = queue.PlayOrder[0] });
                await LoadAndPlayCurrentAsync(cancellationToken).ConfigureAwait(false);
                return;
            }

            if (Continuation is { } fetchMore)
            {
                // A radio queue fetches the next batch and keeps going; on an empty batch it ends.
                var more = await fetchMore(cancellationToken).ConfigureAwait(false);
                if (more.Count > 0)
                {
                    RaiseTrackLeft(endedNaturally);
                    var count = more.Count;
                    var items = new List<PlaybackItem>(queue.Items.Count + count);
                    items.AddRange(queue.Items);
                    items.AddRange(more);
                    List<int>? order = null;
                    if (queue.Order is not null)
                    {
                        order = [.. queue.Order, .. Enumerable.Range(queue.Items.Count, count)];
                    }

                    var position = order is not null ? IndexOf(order, queue.Index) : -1;
                    var nextIndex = order is not null && position >= 0 && position + 1 < order.Count
                        ? order[position + 1]
                        : queue.Index + 1;
                    Volatile.Write(ref _queue, new QueueSnapshot(items, nextIndex, order, queue.RepeatMode));
                    await LoadAndPlayCurrentAsync(cancellationToken).ConfigureAwait(false);
                    return;
                }
            }

            RaiseTrackLeft(endedNaturally);
            _player.Stop();
            Changed?.Invoke();
        }
        finally
        {
            _ = _gate.Release();
        }
    }

    private async Task LoadAndPlayCurrentAsync(CancellationToken cancellationToken)
    {
        if (Volatile.Read(ref _queue).Current is not { } item)
        {
            _player.Stop();
            Changed?.Invoke();
            return;
        }

        await _player.LoadAsync(item, cancellationToken).ConfigureAwait(false);
        _player.Play();
        _leftReported = null;
        TrackStarted?.Invoke(item);
        Changed?.Invoke();
    }

    /// <summary>
    /// Announces that the current track is no longer current — at most once per track, so a queue
    /// that ended and is then stopped by hand does not report the same track twice.
    /// </summary>
    private void RaiseTrackLeft(bool endedNaturally)
    {
        if (Volatile.Read(ref _queue).Current is { } item && !ReferenceEquals(item, _leftReported))
        {
            _leftReported = item;
            TrackLeft?.Invoke(item, endedNaturally);
        }
    }

    private void OnPlayerStateChanged(object? sender, PlaybackState state)
    {
        if (state == PlaybackState.Ended)
        {
            // The backend signals from its own thread, so the advance cannot be awaited here. It is
            // detached but not unobserved: AutoAdvanceAsync reports whatever it fails on.
            _ = AutoAdvanceAsync();
            return;
        }

        Changed?.Invoke();
    }

    private async Task AutoAdvanceAsync()
    {
        try
        {
            await AdvanceAsync(endedNaturally: true, CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _player.Stop();
            Changed?.Invoke();
            Failed?.Invoke(ex);
        }
    }

    private static List<int> BuildShuffleOrder(int count, int currentIndex)
    {
        var order = new List<int>(count);
        if (currentIndex >= 0 && currentIndex < count)
        {
            order.Add(currentIndex);
        }

        var others = new List<int>(count);
        for (var i = 0; i < count; i++)
        {
            if (i != currentIndex)
            {
                others.Add(i);
            }
        }

        for (var i = others.Count - 1; i > 0; i--)
        {
            var j = Random.Shared.Next(i + 1);
            (others[i], others[j]) = (others[j], others[i]);
        }

        order.AddRange(others);
        return order;
    }

    private static int IndexOf(IReadOnlyList<int> order, int index)
    {
        for (var i = 0; i < order.Count; i++)
        {
            if (order[i] == index)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>The queue and the position in it, as one value so readers see a consistent pair.</summary>
    /// <param name="Items">The queued tracks.</param>
    /// <param name="Index">The index of the current track, or -1 when there is none.</param>
    /// <param name="Order">The shuffled playback order, or <see langword="null"/> in list order.</param>
    /// <param name="RepeatMode">The repeat mode of the queue.</param>
    private sealed record QueueSnapshot(
        IReadOnlyList<PlaybackItem> Items,
        int Index,
        IReadOnlyList<int>? Order = null,
        QueueRepeatMode RepeatMode = QueueRepeatMode.None)
    {
        /// <summary>The empty queue.</summary>
        public static QueueSnapshot Empty { get; } = new([], -1);

        /// <summary>The current track, or <see langword="null"/> when the queue is empty.</summary>
        public PlaybackItem? Current => Index >= 0 && Index < Items.Count ? Items[Index] : null;

        /// <summary>The item indices in playback order.</summary>
        public IReadOnlyList<int> PlayOrder => Order ?? Enumerable.Range(0, Items.Count).ToArray();

        /// <summary>Finds the item after the current one in playback order.</summary>
        /// <param name="next">The next item index.</param>
        /// <returns><see langword="true"/> when the current item is not the last one.</returns>
        public bool TryGetNext(out int next)
        {
            var order = PlayOrder;
            var position = IndexOf(order, Index);
            if (position >= 0 && position + 1 < order.Count)
            {
                next = order[position + 1];
                return true;
            }

            next = -1;
            return false;
        }
    }
}
