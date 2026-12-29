using YandexMusic.Exceptions;

namespace YandexMusic.Ynison;

/// <summary>Revision tracking and active-device state reports of protocol v2.</summary>
public partial class YnisonClient
{
    private string CurrentV2Revision(PlaybackState state)
    {
        lock (_stateGate)
        {
            if (_v2Revision.Length > 0)
            {
                return _v2Revision;
            }
        }

        if (state.Queue.Version.Id.Length > 0)
        {
            return state.Queue.Version.Id;
        }

        return state.Status.Version.Id;
    }

    private bool V2RevisionMatches(string expectedRevision, Queue current)
    {
        if (expectedRevision.Length == 0)
        {
            return true;
        }

        lock (_stateGate)
        {
            return _v2RevisionItems.TryGetValue(expectedRevision, out var signature)
                && string.Equals(signature, V2QueueSignature(current), StringComparison.Ordinal);
        }
    }

    private void RememberV2RevisionLocked(string revision, Queue queue)
    {
        if (revision.Length == 0)
        {
            return;
        }

        _v2RevisionItems[revision] = V2QueueSignature(queue);
        _v2RevisionOrder.Enqueue(revision);
        while (_v2RevisionOrder.Count > MaxRememberedRevisions)
        {
            var expired = _v2RevisionOrder.Dequeue();
            _ = _v2RevisionItems.Remove(expired);
        }
    }

    private static string V2QueueSignature(Queue queue)
        => string.Join(
            '\u001f',
            queue.Items.Select(item => (item.Id ?? string.Empty) + "\u001e" + (item.AlbumId ?? string.Empty)));

    internal V2PutYnisonStateRequest PrepareV2StatusReport(PlaybackStatus status, bool publish)
    {
        var now = NowMs();
        var revision = YnisonV2Protocol.NewRevision();
        PlaybackState? previous;
        PlaybackState next;
        lock (_stateGate)
        {
            var previousState = _playbackState ?? throw new YandexMusicYnisonException(
                "No Ynison state has been received yet; await WaitForStateAsync before sending commands.");
            previous = previousState;
            next = previousState with
            {
                Status = status with { Version = new StateVersion(revision, DeviceId, now) },
            };
            _playbackState = next;
            _v2Revision = revision;
            RememberV2RevisionLocked(revision, next.Queue);
        }

        if (publish)
        {
            PublishState(previous, next);
        }

        OnPlaybackStateApplied(previous, next, fromServer: false);
        return YnisonV2Protocol.EncodeStatus(next, revision, now);
    }

    internal V2PutYnisonStateRequest PrepareV2StateReport(Queue queue, PlaybackStatus status, bool publish)
    {
        var now = NowMs();
        var revision = YnisonV2Protocol.NewRevision();
        var version = new StateVersion(revision, DeviceId, now);
        PlaybackState? previous;
        PlaybackState next;
        lock (_stateGate)
        {
            var previousState = _playbackState ?? throw new YandexMusicYnisonException(
                "No Ynison state has been received yet; await WaitForStateAsync before sending commands.");
            previous = previousState;
            next = previousState with
            {
                Queue = queue with { Version = version },
                Status = status with { Version = version },
            };
            _playbackState = next;
            _v2Revision = revision;
            RememberV2RevisionLocked(revision, next.Queue);
        }

        if (publish)
        {
            PublishState(previous, next);
        }

        OnPlaybackStateApplied(previous, next, fromServer: false);
        return YnisonV2Protocol.EncodeState(next, revision, now);
    }

    internal void ApplyV2VolumeLocal(string deviceId, double volume)
    {
        PlaybackState? previous;
        PlaybackState next;
        lock (_stateGate)
        {
            previous = _playbackState;
            if (previous is null)
            {
                return;
            }

            var devices = previous.Devices
                .Select(device => string.Equals(device.Id, deviceId, StringComparison.Ordinal)
                    ? device with { Volume = volume }
                    : device)
                .ToList();
            next = previous with { Devices = devices };
            _playbackState = next;
        }

        PublishState(previous, next);
        OnPlaybackStateApplied(previous, next, fromServer: false);
    }
}
