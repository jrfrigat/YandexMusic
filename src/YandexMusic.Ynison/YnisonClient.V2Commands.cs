using YandexMusic.Exceptions;

namespace YandexMusic.Ynison;

/// <summary>Protocol v2 command sending and local active-device command execution.</summary>
public partial class YnisonClient
{
    private static readonly HashSet<Capability> V2Capabilities = new()
    {
        Capability.Playback,
        Capability.PlaybackSpeed,
        Capability.Repeat,
        Capability.Shuffle,
        Capability.EditQueue,
        Capability.StartSource,
        Capability.Volume,
        Capability.Transfer,
        Capability.MuteEvents,
        Capability.PrivateGroup,
        Capability.Spectator,
    };

    private async Task SendV2PlayerCommandAsync(
        V2PlayerCommand command,
        Queue? expected,
        CancellationToken cancellationToken)
    {
        var state = RequirePublicState();
        CheckExpectedV2(state.Queue, expected);

        if (CanPlayLocally && string.Equals(state.ActiveDeviceId, DeviceId, StringComparison.Ordinal))
        {
            await ApplyV2LocalCommandAsync(command, fromServer: false, cancellationToken: cancellationToken).ConfigureAwait(false);
            return;
        }

        if (string.IsNullOrEmpty(state.ActiveDeviceId) || state.ActiveDevice is null)
        {
            throw new YandexMusicYnisonNoActiveDeviceException(
                "There is no active device, so playback cannot be controlled.");
        }

        var revision = CurrentV2Revision(state);
        var request = YnisonV2Protocol.CreateRequest(new V2PutYnisonStateRequest
        {
            PlayerCommand = command with { ExpectedRevision = revision },
        });
        await SendV2RequestRawAsync(request, cancellationToken).ConfigureAwait(false);
    }

    private static bool TryValidateV2Command(V2PlayerCommand command, out Exception? error)
    {
        error = null;
        if (command.SetRepeatMode is { } repeat && !YnisonV2CommandCodec.IsKnownRepeat(repeat.RepeatMode))
        {
            error = new YandexMusicYnisonUnsupportedException(
                $"Unknown Ynison v2 repeat mode: {repeat.RepeatMode}.");
            return false;
        }

        if (command.SetShuffleMode is { } shuffle && !YnisonV2CommandCodec.IsKnownShuffle(shuffle.ShuffleMode))
        {
            error = new YandexMusicYnisonUnsupportedException(
                $"Unknown Ynison v2 shuffle mode: {shuffle.ShuffleMode}.");
            return false;
        }

        if (command.SetPlaybackSpeed is { } speed && !YnisonV2Protocol.IsValidSpeed(speed.Speed))
        {
            error = new YandexMusicYnisonUnsupportedException(
                $"Invalid Ynison v2 playback speed: {speed.Speed}.");
            return false;
        }

        if (command.PerformPlaybackRequest is { } request)
        {
            try
            {
                _ = YnisonV2CommandCodec.DecodePerformPlaybackRequest(request);
            }
            catch (YandexMusicYnisonUnsupportedException ex)
            {
                error = ex;
                return false;
            }
        }

        if (!HasKnownV2Command(command))
        {
            error = new YandexMusicYnisonUnsupportedException(
                $"Unknown Ynison v2 player command: {YnisonV2CommandCodec.DescribeCommand(command)}.");
            return false;
        }

        return true;
    }

    private static bool HasKnownV2Command(V2PlayerCommand command)
        => command.Play is not null
            || command.Pause is not null
            || command.Next is not null
            || command.Prev is not null
            || command.Seek is not null
            || command.PlayItem is not null
            || command.SetRepeatMode is not null
            || command.SetShuffleMode is not null
            || command.SetPlaybackSpeed is not null
            || command.AddTracksToQueue is not null
            || command.MoveInQueue is not null
            || command.RemoveFromQueue is not null
            || command.PerformPlaybackRequest is not null;

    private async Task ApplyV2LocalCommandAsync(
        V2PlayerCommand command,
        bool fromServer,
        CancellationToken cancellationToken)
    {
        var state = RequirePublicState();
        PlaybackState next;
        V2ReportKind kind;
        if (command.PerformPlaybackRequest is { } request)
        {
            var provider = _options.QueueProvider
                ?? throw new YandexMusicYnisonUnsupportedException(
                    "Starting a source on the active device requires a configured queue provider.");
            var data = YnisonV2CommandCodec.DecodePerformPlaybackRequest(request);
            var buildNumber = Interlocked.Increment(ref _buildNumber);
            var built = await provider.BuildAsync(data.Source, data.Options, cancellationToken).ConfigureAwait(false);
            if (Interlocked.Read(ref _buildNumber) != buildNumber)
            {
                throw new YandexMusicYnisonConflictException(
                    "The start was superseded by another queue start while building.");
            }

            state = RequirePublicState();
            var queue = YnisonQueueOps.Normalize(built.Source is null ? built with { Source = data.Source } : built);
            if (data.Options.RepeatMode != RepeatMode.None && data.Options.RepeatMode != RepeatMode.Unspecified)
            {
                queue = queue with { RepeatMode = data.Options.RepeatMode };
            }

            if (data.Options.Shuffle && !queue.IsShuffled)
            {
                queue = YnisonQueueOps.SetShuffle(queue, enabled: true);
            }

            if (queue.CurrentItem is null)
            {
                throw new YandexMusicYnisonQueueBoundaryException("The queue has no items to play.");
            }

            var position = queue.IsStartReplaced ? 0 : Math.Max(0, data.Options.PositionMs);
            var status = RestartStatus(state.Status, queue, paused: false, resetSpeed: true) with { PositionMs = position };
            next = state with { Queue = queue, Status = status };
            kind = V2ReportKind.State;
        }
        else
        {
            next = ApplyV2PlayerCommandCore(state, command, NowMs(), out kind);
        }

        await ApplyV2LocalStateAndReportAsync(next, kind, fromServer, cancellationToken).ConfigureAwait(false);
    }

    private PlaybackState ApplyV2PlayerCommandCore(
        PlaybackState state,
        V2PlayerCommand command,
        long now,
        out V2ReportKind kind)
    {
        kind = V2ReportKind.Status;
        if (state.Queue.Type == QueueType.Unknown)
        {
            throw new YandexMusicYnisonUnsupportedException(
                "The current queue is not supported by the library; start another queue first.");
        }

        if (command.Play is not null)
        {
            RequireV2Item(state);
            var status = FreezeStatus(state.Status, now);
            if (status.Paused && status.DurationMs > 0 && status.PositionMs >= status.DurationMs)
            {
                status = RestartStatus(state.Status, state.Queue, paused: false, resetSpeed: false);
            }
            else
            {
                status = status with { Paused = false };
            }

            kind = V2ReportKind.Status;
            return state with { Status = status };
        }

        if (command.Pause is not null)
        {
            RequireV2Item(state);
            kind = V2ReportKind.Status;
            return state with { Status = FreezeStatus(state.Status, now) with { Paused = true } };
        }

        if (command.Next is not null)
        {
            RequireV2Item(state);
            var queue = state.Queue;
            var neighbour = YnisonQueueOps.FindNeighbour(queue, 1, queue.RepeatMode == RepeatMode.All);
            if (neighbour is not null)
            {
                queue = YnisonQueueOps.Select(queue, neighbour.Value);
            }
            else if (queue.Wave is { Recommended.Count: > 0 })
            {
                queue = YnisonQueueOps.TakeRecommendation(queue);
            }
            else
            {
                throw new YandexMusicYnisonQueueBoundaryException("There is no next item in the queue.");
            }

            kind = V2ReportKind.State;
            return state with
            {
                Queue = queue,
                Status = RestartStatus(state.Status, queue, paused: null, resetSpeed: false),
            };
        }

        if (command.Prev is { } prev)
        {
            RequireV2Item(state);
            var queue = state.Queue;
            var neighbour = YnisonQueueOps.FindNeighbour(queue, -1, queue.RepeatMode == RepeatMode.All);
            var progress = state.Status.GetPositionMs(now);
            var threshold = (_options.PlayerSettings ?? new PlayerSettings()).PreviousThresholdMs;
            if (!prev.Force && (neighbour is null || progress > threshold))
            {
                kind = V2ReportKind.Status;
                return state with
                {
                    Status = state.Status with { PositionMs = 0, TimestampMs = now },
                };
            }

            if (neighbour is null)
            {
                throw new YandexMusicYnisonQueueBoundaryException("There is no previous item in the queue.");
            }

            queue = YnisonQueueOps.Select(queue, neighbour.Value);
            kind = V2ReportKind.State;
            return state with
            {
                Queue = queue,
                Status = RestartStatus(state.Status, queue, paused: null, resetSpeed: false),
            };
        }

        if (command.Seek is { } seek)
        {
            RequireV2Item(state);
            var position = Math.Max(0, seek.PositionMs);
            if (state.Status.DurationMs > 0)
            {
                position = Math.Min(position, state.Status.DurationMs);
            }

            kind = V2ReportKind.Status;
            return state with
            {
                Status = state.Status with { PositionMs = position, TimestampMs = now },
            };
        }

        if (command.PlayItem is { } playItem)
        {
            YnisonQueueOps.RequireIndex(state.Queue, playItem.Index);
            var queue = YnisonQueueOps.Select(state.Queue, playItem.Index);
            kind = V2ReportKind.State;
            return state with
            {
                Queue = queue,
                Status = RestartStatus(state.Status, queue, paused: false, resetSpeed: false),
            };
        }

        if (command.SetRepeatMode is { } repeat)
        {
            if (!YnisonV2CommandCodec.IsKnownRepeat(repeat.RepeatMode))
            {
                throw new YandexMusicYnisonUnsupportedException(
                    $"Unknown Ynison v2 repeat mode: {repeat.RepeatMode}.");
            }

            kind = V2ReportKind.Options;
            return state with
            {
                Queue = state.Queue with { RepeatMode = YnisonV2QueueCodec.DecodeRepeat(repeat.RepeatMode) },
            };
        }

        if (command.SetShuffleMode is { } shuffle)
        {
            if (!YnisonV2CommandCodec.IsKnownShuffle(shuffle.ShuffleMode))
            {
                throw new YandexMusicYnisonUnsupportedException(
                    $"Unknown Ynison v2 shuffle mode: {shuffle.ShuffleMode}.");
            }

            kind = V2ReportKind.Options;
            return state with
            {
                Queue = YnisonQueueOps.SetShuffle(state.Queue, YnisonV2QueueCodec.DecodeShuffle(shuffle.ShuffleMode)),
            };
        }

        if (command.SetPlaybackSpeed is { } speedCommand)
        {
            if (!YnisonV2Protocol.IsValidSpeed(speedCommand.Speed))
            {
                throw new YandexMusicYnisonUnsupportedException(
                    $"Invalid Ynison v2 playback speed: {speedCommand.Speed}.");
            }

            RequireV2Item(state);
            kind = V2ReportKind.Status;
            return state with
            {
                Status = FreezeStatus(state.Status, now) with { Speed = speedCommand.Speed },
            };
        }

        if (command.AddTracksToQueue is { } addTracks)
        {
            var data = YnisonV2CommandCodec.DecodeAddTracks(addTracks);
            var batchId = Guid.NewGuid().ToString("N");
            var prepared = data.Items
                .Select(item =>
                {
                    var withSource = item.WithSource(data.Source);
                    return withSource.BatchId is null ? withSource with { BatchId = batchId } : withSource;
                })
                .ToList();
            var wasEmpty = state.CurrentItem is null && prepared.Count > 0;
            var queue = YnisonQueueOps.Insert(state.Queue, prepared, data.InsertIndex);
            var status = wasEmpty
                ? RestartStatus(state.Status, queue, paused: null, resetSpeed: false)
                : FreezeStatus(state.Status, now);
            kind = V2ReportKind.State;
            return state with { Queue = queue, Status = status };
        }

        if (command.MoveInQueue is { } move)
        {
            var queue = YnisonQueueOps.Move(state.Queue, move.SourceIndex, move.DestinationIndex);
            kind = V2ReportKind.State;
            return state with { Queue = queue, Status = FreezeStatus(state.Status, now) };
        }

        if (command.RemoveFromQueue is { } remove)
        {
            var indices = remove.Indices.ToList();
            var queue = YnisonQueueOps.Remove(state.Queue, indices);
            var isReload = indices.Contains(state.Queue.CurrentIndex);
            bool? paused = queue.CurrentItem is null ? true : null;
            var status = isReload
                ? RestartStatus(state.Status, queue, paused, resetSpeed: false)
                : FreezeStatus(state.Status, now);
            kind = V2ReportKind.State;
            return state with { Queue = queue, Status = status };
        }

        throw new YandexMusicYnisonUnsupportedException(
            $"Unknown Ynison v2 player command: {YnisonV2CommandCodec.DescribeCommand(command)}.");
    }

    private async Task ApplyV2LocalStateAndReportAsync(
        PlaybackState nextBase,
        V2ReportKind kind,
        bool fromServer,
        CancellationToken cancellationToken)
    {
        var now = NowMs();
        var revision = YnisonV2Protocol.NewRevision();
        var version = new StateVersion(revision, DeviceId, now);
        PlaybackState? previous;
        PlaybackState next;
        lock (_stateGate)
        {
            previous = _playbackState;
            next = kind == V2ReportKind.Status
                ? nextBase with { Status = nextBase.Status with { Version = version } }
                : nextBase with
                {
                    Queue = nextBase.Queue with { Version = version },
                    Status = nextBase.Status with { Version = version },
                };
            _playbackState = next;
            _v2Revision = revision;
            RememberV2RevisionLocked(revision, next.Queue);
        }

        PublishState(previous, next);
        OnPlaybackStateApplied(previous, next, fromServer);
        var request = kind switch
        {
            V2ReportKind.Status => YnisonV2Protocol.EncodeStatus(next, revision, now),
            V2ReportKind.Options => YnisonV2Protocol.EncodeOptions(next, revision, now),
            _ => YnisonV2Protocol.EncodeState(next, revision, now),
        };
        await SendV2ReportBestEffortAsync(request, cancellationToken).ConfigureAwait(false);
    }

    private static void RequireV2Item(PlaybackState state)
    {
        if (state.CurrentItem is null)
        {
            throw new YandexMusicYnisonQueueBoundaryException("The queue is empty.");
        }
    }

    private static void CheckExpectedV2(Queue current, Queue? expected)
    {
        if (expected is null)
        {
            return;
        }

        if (expected.Generation != 0 && expected.Generation != current.Generation)
        {
            throw new YandexMusicYnisonConflictException("The queue has changed since the expected snapshot was taken.");
        }

        if (expected.Items.Count != current.Items.Count)
        {
            throw new YandexMusicYnisonConflictException("The queue has changed since the expected snapshot was taken.");
        }

        for (var i = 0; i < expected.Items.Count; i++)
        {
            if (!expected.Items[i].SameItem(current.Items[i]))
            {
                throw new YandexMusicYnisonConflictException(
                    "The queue has changed since the expected snapshot was taken.");
            }
        }
    }
}
