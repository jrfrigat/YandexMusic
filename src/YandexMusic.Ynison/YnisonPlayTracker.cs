namespace YandexMusic.Ynison;

/// <summary>Why a tracked listening ended; values match the <c>changeReason</c> report field.</summary>
internal enum PlayChangeReason
{
    /// <summary>The track played to its end.</summary>
    Finish,

    /// <summary>The track was skipped to the next one.</summary>
    Skip,

    /// <summary>The track was switched to the previous one.</summary>
    BackSkip,

    /// <summary>Another track or another queue was selected.</summary>
    OtherTrack,

    /// <summary>The device stopped playing before the track finished.</summary>
    InProgress,
}

/// <summary>The kind of a listening report event.</summary>
internal enum YnisonPlayEventKind
{
    /// <summary>A listening started.</summary>
    Started,

    /// <summary>The position should be saved.</summary>
    Progress,

    /// <summary>A listening ended.</summary>
    Ended,
}

/// <summary>One listening of a queue item.</summary>
internal sealed record YnisonTrackedPlay
{
    public required string Id { get; init; }

    public required QueueItem Item { get; init; }

    public required Queue Queue { get; init; }

    public long StartedMs { get; init; }

    public long StartPositionMs { get; init; }

    public long PositionMs { get; init; }

    public long DurationMs { get; init; }

    public long PlayedMs { get; init; }

    public bool IsRepeated { get; init; }

    public bool WasPaused { get; init; }

    public bool WasSeeked { get; init; }
}

/// <summary>A listening event built from player states.</summary>
/// <param name="Kind">The event kind.</param>
/// <param name="Play">The listening snapshot at the event.</param>
/// <param name="AtMs">The event time in Unix milliseconds.</param>
/// <param name="Reason">Why the listening ended, for an ended event.</param>
internal sealed record YnisonPlayEvent(
    YnisonPlayEventKind Kind,
    YnisonTrackedPlay Play,
    long AtMs,
    PlayChangeReason? Reason = null);

/// <summary>
/// Turns player states into listening events. Played time is real sounding time at any speed:
/// pauses, seeks and buffering are excluded.
/// </summary>
internal sealed class YnisonPlayTracker
{
    internal const long ProgressIntervalMs = 30_000;
    private const long EndToleranceMs = 2000;
    private const long StartToleranceMs = 1000;
    private const long SeekToleranceMs = 2000;
    private const long RoundingMs = 500;

    private readonly Func<string> _newId;
    private YnisonTrackedPlay? _play;
    private PlaybackState _state = new();
    private long _observedMs;
    private long _savedMs;
    private long? _finishedPositionMs;

    internal YnisonPlayTracker(Func<string> newId, long startedMs = 0)
    {
        _newId = newId;
        _observedMs = startedMs;
    }

    internal List<YnisonPlayEvent> Observe(PlaybackState state, bool isActive, long atMs)
    {
        if (atMs < _observedMs)
        {
            return [];
        }

        if (!isActive)
        {
            return Interrupt(atMs);
        }

        return Change(state, atMs, isMeasured: false);
    }

    internal List<YnisonPlayEvent> Poll(PlaybackState state, bool isActive, long nowMs)
    {
        if (!isActive)
        {
            return Interrupt(nowMs);
        }

        var changedMs = state.Status.TimestampMs;
        if (_play is null)
        {
            changedMs = Math.Max(changedMs, _observedMs);
        }

        var events = new List<YnisonPlayEvent>(Observe(state, isActive: true, Math.Min(changedMs, nowMs)));
        var activePlay = _play;
        if (activePlay is null || _state.Status.Paused || nowMs - _savedMs < ProgressIntervalMs)
        {
            return events;
        }

        var play = activePlay with { PositionMs = _state.Status.GetPositionMs(nowMs) };
        events.Add(SaveProgress(play, nowMs));
        return events;
    }

    internal List<YnisonPlayEvent> Measure(PlaybackState previous, PlaybackState state, long nowMs)
    {
        var events = new List<YnisonPlayEvent>(Poll(previous, isActive: true, nowMs));
        var atMs = Math.Max(state.Status.TimestampMs, _observedMs);
        events.AddRange(Change(state, atMs, isMeasured: true));
        return events;
    }

    internal List<YnisonPlayEvent> Finish(PlaybackState state, long nowMs)
    {
        var events = new List<YnisonPlayEvent>(Poll(state, isActive: true, nowMs));
        _observedMs = Math.Max(_observedMs, nowMs);
        var activePlay = _play;
        if (activePlay is not null)
        {
            _finishedPositionMs = _state.Status.GetPositionMs(nowMs);
            events.Add(End(activePlay, PlayChangeReason.Finish, nowMs, isNatural: true));
        }

        return events;
    }

    internal List<YnisonPlayEvent> Interrupt(long nowMs)
    {
        _observedMs = Math.Max(_observedMs, nowMs);
        var activePlay = _play;
        if (activePlay is null)
        {
            return [];
        }

        var reason = IsNearEnd(activePlay, nowMs) ? PlayChangeReason.Finish : PlayChangeReason.InProgress;
        return [End(activePlay, reason, nowMs)];
    }

    private List<YnisonPlayEvent> Change(PlaybackState state, long atMs, bool isMeasured)
    {
        var events = new List<YnisonPlayEvent>();
        var activePlay = _play;
        if (activePlay is not null)
        {
            var reason = GetChangeReason(activePlay, state, atMs);
            if (reason is null)
            {
                var continued = Continue(activePlay, state.Status, atMs, isMeasured);
                _play = continued;
                events.AddRange(GetPauseProgress(continued, state.Status, atMs));
            }
            else
            {
                var isNatural = reason == PlayChangeReason.Finish && IsSameItem(state.Queue);
                events.Add(End(activePlay, reason.Value, atMs, isNatural));
            }
        }

        var canStart = _play is null && CanStart(state, atMs);
        _state = state;
        _observedMs = atMs;
        if (canStart)
        {
            events.Add(Start(state, atMs));
        }

        return events;
    }

    private YnisonPlayEvent Start(PlaybackState state, long atMs)
    {
        var item = state.Queue.Items[state.Queue.CurrentIndex];
        var positionMs = state.Status.GetPositionMs(atMs);
        var durationMs = state.Status.DurationMs > 0 ? state.Status.DurationMs : item.DurationMs;
        _finishedPositionMs = null;
        _savedMs = atMs;
        _play = new YnisonTrackedPlay
        {
            Id = _newId(),
            Item = item,
            Queue = state.Queue,
            StartedMs = atMs,
            StartPositionMs = positionMs,
            PositionMs = positionMs,
            DurationMs = durationMs,
        };
        return new YnisonPlayEvent(YnisonPlayEventKind.Started, _play, atMs);
    }

    private YnisonTrackedPlay Continue(YnisonTrackedPlay play, PlaybackStatus status, long atMs, bool isMeasured)
    {
        var previous = _state.Status;
        var positionMs = status.GetPositionMs(atMs);
        var expectedMs = previous.GetPositionMs(atMs);
        var canLag = isMeasured || previous.Paused != status.Paused;
        var isBuffered = canLag && play.PositionMs <= positionMs && positionMs < expectedMs;
        var reachedMs = isBuffered ? positionMs : expectedMs;
        var isSeeked = !isBuffered && Math.Abs(positionMs - expectedMs) > SeekToleranceMs;
        return play with
        {
            PositionMs = positionMs,
            DurationMs = status.DurationMs > 0 ? status.DurationMs : play.DurationMs,
            PlayedMs = play.PlayedMs + GetSoundedMs(play, reachedMs),
            WasPaused = play.WasPaused || status.Paused,
            WasSeeked = play.WasSeeked || isSeeked,
        };
    }

    private long GetSoundedMs(YnisonTrackedPlay play, long positionMs)
    {
        var speed = _state.Status.Speed;
        var divisor = speed > 0 ? speed : 1.0;
        return (long)Math.Round(Math.Max(0, positionMs - play.PositionMs) / divisor, MidpointRounding.ToEven);
    }

    private YnisonPlayEvent End(YnisonTrackedPlay play, PlayChangeReason reason, long atMs, bool isNatural = false)
    {
        var positionMs = _state.Status.GetPositionMs(atMs);
        var playedMs = play.PlayedMs + GetSoundedMs(play, positionMs);
        if (reason == PlayChangeReason.Finish && play.DurationMs > 0)
        {
            positionMs = play.DurationMs;
        }

        if (Math.Abs(play.DurationMs - playedMs) < RoundingMs)
        {
            playedMs = play.DurationMs;
        }

        _play = null;
        var ended = play with
        {
            PositionMs = positionMs,
            PlayedMs = playedMs,
            IsRepeated = isNatural && _state.Queue.RepeatMode == RepeatMode.One,
        };
        return new YnisonPlayEvent(YnisonPlayEventKind.Ended, ended, atMs, reason);
    }

    private List<YnisonPlayEvent> GetPauseProgress(YnisonTrackedPlay play, PlaybackStatus status, long atMs)
    {
        if (!status.Paused || _state.Status.Paused)
        {
            return [];
        }

        return [SaveProgress(play, atMs)];
    }

    private YnisonPlayEvent SaveProgress(YnisonTrackedPlay play, long atMs)
    {
        _savedMs = atMs;
        return new YnisonPlayEvent(YnisonPlayEventKind.Progress, play, atMs);
    }

    private PlayChangeReason? GetChangeReason(YnisonTrackedPlay play, PlaybackState state, long atMs)
    {
        var isNearEnd = IsNearEnd(play, atMs);
        var positionMs = state.Status.GetPositionMs(atMs);
        var expectedMs = _state.Status.GetPositionMs(atMs);
        var isRestarted = positionMs <= StartToleranceMs && positionMs < expectedMs - SeekToleranceMs;

        if (!IsSameItem(state.Queue))
        {
            return isNearEnd ? PlayChangeReason.Finish : GetDirection(_state.Queue, state.Queue);
        }

        if (isRestarted && state.Queue.Generation != _state.Queue.Generation)
        {
            return isNearEnd ? PlayChangeReason.Finish : PlayChangeReason.OtherTrack;
        }

        if (isRestarted && isNearEnd && state.Queue.RepeatMode != RepeatMode.None)
        {
            return PlayChangeReason.Finish;
        }

        if (state.Status.Paused && 0 < play.DurationMs && play.DurationMs <= positionMs)
        {
            return isNearEnd ? PlayChangeReason.Finish : PlayChangeReason.Skip;
        }

        return null;
    }

    private bool IsStillFinished(long positionMs)
    {
        if (_finishedPositionMs is null || positionMs <= StartToleranceMs)
        {
            return false;
        }

        return positionMs >= _finishedPositionMs.Value - SeekToleranceMs;
    }

    private bool IsNearEnd(YnisonTrackedPlay play, long atMs)
    {
        var positionMs = _state.Status.GetPositionMs(atMs);
        return play.DurationMs > 0 && positionMs >= play.DurationMs - EndToleranceMs;
    }

    private bool IsSameItem(Queue queue)
    {
        var previous = _state.Queue;
        var previousItem = previous.CurrentItem;
        var currentItem = queue.CurrentItem;
        if (previousItem is null || currentItem is null || previousItem.Id != currentItem.Id)
        {
            return false;
        }

        var isSameList = previous.Items.Count == queue.Items.Count;
        for (var i = 0; isSameList && i < previous.Items.Count; i++)
        {
            isSameList = string.Equals(previous.Items[i].Id, queue.Items[i].Id, StringComparison.Ordinal);
        }

        return !isSameList || previous.CurrentIndex == queue.CurrentIndex;
    }

    private bool CanStart(PlaybackState state, long atMs)
    {
        var item = state.CurrentItem;
        if (item is null || item.Type != ItemType.Track || !YnisonPlayReports.IsCatalogueTrack(item) || state.Status.Paused)
        {
            return false;
        }

        var positionMs = state.Status.GetPositionMs(atMs);
        if (IsSameItem(state.Queue) && IsStillFinished(positionMs))
        {
            return false;
        }

        return state.Status.DurationMs <= 0 || positionMs < state.Status.DurationMs;
    }

    private static PlayChangeReason GetDirection(Queue previous, Queue queue)
    {
        if (previous.Generation != queue.Generation || queue.CurrentItem is null)
        {
            return PlayChangeReason.OtherTrack;
        }

        var wrap = previous.RepeatMode == RepeatMode.All;
        var nextIndex = YnisonQueueOps.FindNeighbour(previous, 1, wrap);
        var expectedNext = nextIndex ?? previous.Items.Count;
        if (queue.CurrentIndex == expectedNext)
        {
            return PlayChangeReason.Skip;
        }

        var backIndex = YnisonQueueOps.FindNeighbour(previous, -1, wrap);
        if (backIndex is int back && queue.CurrentIndex == back)
        {
            return PlayChangeReason.BackSkip;
        }

        return PlayChangeReason.OtherTrack;
    }
}
