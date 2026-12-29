namespace YandexMusic.Ynison;

/// <summary>
/// Converts the protocol-independent playback models back into raw protocol v1 messages.
/// </summary>
internal static partial class YnisonStateMapper
{
    private static QueueEntityType EncodeEntityType(Source? source)
        => source?.Type switch
        {
            SourceType.Album => QueueEntityType.Album,
            SourceType.Playlist => QueueEntityType.Playlist,
            SourceType.Artist => QueueEntityType.Artist,
            SourceType.Wave => QueueEntityType.Radio,
            SourceType.Generative => QueueEntityType.Generative,
            SourceType.FmRadio => QueueEntityType.FmRadio,
            SourceType.VideoClips => QueueEntityType.VideoWave,
            _ => QueueEntityType.Various,
        };

    private static string EncodeEntityId(Source? source)
    {
        if (source is null)
        {
            return string.Empty;
        }

        return source.Type == SourceType.Wave
            ? source.Seeds.Count > 0 ? source.Seeds[0] : string.Empty
            : source.Id;
    }

    /// <summary>Encodes a public queue into the protocol v1 shape, preserving unknown raw fields.</summary>
    /// <param name="queue">The queue to encode.</param>
    /// <param name="deviceId">The device making the change.</param>
    /// <returns>The raw protocol queue.</returns>
    internal static PlayerQueue EncodeQueue(Queue queue, string deviceId)
    {
        ArgumentNullException.ThrowIfNull(queue);

        var rawQueue = queue.RawQueue;
        var source = queue.Source;
        var table = new YnisonSourceTable(rawQueue?.Queue?.WaveQueue?.EntityOptions?.TrackSources);
        var recommended = queue.Wave?.Recommended ?? Array.Empty<QueueItem>();
        var playables = new List<Playable>(queue.Items.Count + (recommended.Count > 0 ? 1 : 0));
        foreach (var item in queue.Items)
        {
            playables.Add(EncodePlayable(item, table));
        }

        if (recommended.Count > 0)
        {
            playables.Add(EncodePlayable(recommended[0], table));
        }

        var shuffle = BuildShuffle(queue, recommended.Count > 0);

        var wave = queue.Wave;
        var waveOptions = new WaveQueueEntityOptions
        {
            WaveEntityOptional = wave is not null
                ? new WaveSession(wave.SessionId) { Seeds = wave.Seeds }
                : rawQueue?.Queue?.WaveQueue?.EntityOptions?.WaveEntityOptional,
            TrackSources = table.Entries,
            UnknownFields = rawQueue?.Queue?.WaveQueue?.EntityOptions?.UnknownFields,
        };

        var waveQueue = new WaveQueue
        {
            RecommendedPlayableList = recommended.Select(item => EncodePlayable(item, table)).ToList(),
            LivePlayableIndex = queue.LiveIndex,
            EntityOptions = waveOptions,
            NavigationIdOptional = queue.Analytics.NavigationId,
            PlaybackActionIdOptional = queue.Analytics.PlaybackActionId,
            UnknownFields = rawQueue?.Queue?.WaveQueue?.UnknownFields,
        };

        var typedQueue = EncodeTypedQueue(queue, waveQueue, rawQueue);
        var addingOptions = wave is not null
            ? new PlayerQueuePlayerQueueOptions(new PlayerQueueRadioOptions(wave.SessionId))
            : rawQueue?.AddingOptionsOptional;

        return new PlayerQueue(
            EntityId: EncodeEntityId(source),
            EntityType: EncodeEntityType(source),
            Queue: typedQueue,
            CurrentPlayableIndex: queue.CurrentIndex,
            Options: new PlayerStateOptions(queue.RepeatMode == RepeatMode.Unspecified ? RepeatMode.None : queue.RepeatMode),
            Version: NewVersion(deviceId),
            ShuffleOptional: shuffle,
            EntityContext: (QueueEntityContext)(int)(source?.Context ?? SourceContext.Default),
            FromOptional: queue.Analytics.From,
            InitialEntityOptional: rawQueue?.InitialEntityOptional,
            AddingOptionsOptional: addingOptions,
            NavigationIdOptional: queue.Analytics.NavigationId,
            FilterOptional: source?.FilterId,
            PlaybackActionIdOptional: queue.Analytics.PlaybackActionId)
        {
            PlayableList = playables,
            UnknownFields = rawQueue?.UnknownFields,
        };
    }

    /// <summary>Checks whether the current queue still matches an expected snapshot.</summary>
    /// <param name="expected">The queue the caller saw.</param>
    /// <param name="current">The queue currently in the session.</param>
    /// <returns><see langword="true"/> when they can be considered the same queue.</returns>
    internal static bool QueueMatchesExpected(Queue expected, Queue current)
    {
        if (ReferenceEquals(expected, current))
        {
            return true;
        }

        if (expected.Items.Count != current.Items.Count
            || expected.CurrentIndex != current.CurrentIndex
            || expected.Type != current.Type)
        {
            return false;
        }

        for (var i = 0; i < expected.Items.Count; i++)
        {
            if (!expected.Items[i].SameItem(current.Items[i]))
            {
                return false;
            }
        }

        if (expected.Generation != 0 && expected.Generation != current.Generation)
        {
            return false;
        }

        return string.IsNullOrEmpty(expected.Version.Id)
            || (expected.Version.Id == current.Version.Id && expected.Version.DeviceId == current.Version.DeviceId);
    }

    /// <summary>Creates the raw playing status from the public one, preserving unknown fields when possible.</summary>
    /// <param name="status">The public status.</param>
    /// <param name="version">The new version to stamp.</param>
    /// <returns>The raw status.</returns>
    internal static PlayingStatus EncodeStatus(PlaybackStatus status, UpdateVersion version)
    {
        ArgumentNullException.ThrowIfNull(status);
        var raw = status.RawStatus;
        var duration = Math.Max(0, status.DurationMs);
        var position = Math.Min(Math.Max(0, status.PositionMs), duration > 0 ? duration : long.MaxValue);
        return new PlayingStatus(
            position,
            duration,
            status.Paused,
            status.Speed > 0 ? status.Speed : 1.0,
            version)
        {
            UnknownFields = raw?.UnknownFields,
        };
    }

    private static Playable EncodePlayable(QueueItem item, YnisonSourceTable table)
    {
        var raw = item.RawPlayable;
        var playableType = (PlayableType)(int)item.Type;
        var trackInfo = item.Type == ItemType.Track
            ? new TrackInfo(table.GetKey(item.Source), item.BatchId)
            : raw?.TrackInfo;
        if (raw is not null)
        {
            return raw with
            {
                PlayableId = item.Id,
                AlbumIdOptional = item.AlbumId,
                PlayableType = playableType,
                From = item.Analytics.From,
                Title = item.Title,
                CoverUrlOptional = item.CoverUrl,
                NavigationIdOptional = item.Analytics.NavigationId,
                PlaybackActionIdOptional = item.Analytics.PlaybackActionId,
                TrackInfo = trackInfo,
            };
        }

        return new Playable(
            item.Id,
            item.AlbumId,
            playableType,
            item.Analytics.From,
            item.Title,
            item.CoverUrl,
            VideoClipInfo: item.Type == ItemType.VideoClip ? new VideoClipInfo(VideoClipRecommendationType.Unspecified) : null,
            TrackInfo: trackInfo,
            NavigationIdOptional: item.Analytics.NavigationId,
            PlaybackActionIdOptional: item.Analytics.PlaybackActionId);
    }

    private static Shuffle BuildShuffle(Queue queue, bool hasPreview)
    {
        if (queue.Shuffle is null || !YnisonQueueOps.IsValidOrder(queue.Shuffle, queue.Items.Count))
        {
            return new Shuffle();
        }

        var indices = queue.Shuffle.ToList();
        if (hasPreview)
        {
            indices.Add(queue.Items.Count);
        }

        return new Shuffle { PlayableIndices = indices };
    }

    private static PlayerQueueQueue EncodeTypedQueue(Queue queue, WaveQueue waveQueue, PlayerQueue? rawQueue)
    {
        var unknown = rawQueue?.Queue?.UnknownFields;
        return queue.Type switch
        {
            QueueType.Generative => new PlayerQueueQueue(GenerativeQueue: new GenerativeQueue(queue.Id)) { UnknownFields = unknown },
            QueueType.FmRadio => new PlayerQueueQueue(FmRadioQueue: new FmRadioQueue(queue.Id)) { UnknownFields = unknown },
            QueueType.VideoClips => new PlayerQueueQueue(VideoWaveQueue: new VideoWaveQueue(queue.Id)) { UnknownFields = unknown },
            QueueType.LocalTracks => new PlayerQueueQueue(LocalTracksQueue: new LocalTracksQueue()) { UnknownFields = unknown },
            QueueType.Unknown when rawQueue?.Queue is not null => rawQueue!.Queue!,
            _ => new PlayerQueueQueue(WaveQueue: waveQueue) { UnknownFields = unknown },
        };
    }

}
