namespace YandexMusic.Ynison;

/// <summary>Queue, options and fallback metadata encoding for protocol v2.</summary>
internal static class YnisonV2QueueCodec
{
    public static RepeatMode DecodeRepeat(string? value) => value switch
    {
        "REPEAT_MODE_ONE" => RepeatMode.One,
        "REPEAT_MODE_ALL" => RepeatMode.All,
        "REPEAT_MODE_NONE_BY_DEFAULT" => RepeatMode.None,
        _ when YnisonV2Wire.TryEnumNumber(value, out var number) => number switch
        {
            1 => RepeatMode.One,
            2 => RepeatMode.All,
            _ => RepeatMode.None,
        },
        _ => RepeatMode.None,
    };

    public static string EncodeRepeat(RepeatMode mode) => mode switch
    {
        RepeatMode.One => "REPEAT_MODE_ONE",
        RepeatMode.All => "REPEAT_MODE_ALL",
        _ => "REPEAT_MODE_NONE_BY_DEFAULT",
    };

    public static bool DecodeShuffle(string? value)
        => string.Equals(value, "SHUFFLE_MODE_ON", StringComparison.Ordinal)
            || (YnisonV2Wire.TryEnumNumber(value, out var number) && number == 1);

    public static string EncodeShuffleMode(bool enabled) => enabled ? "SHUFFLE_MODE_ON" : "SHUFFLE_MODE_OFF_BY_DEFAULT";

    public static Queue DecodeQueue(V2PlayerState message, StateVersion version)
    {
        var raw = message.Queue ?? new V2PlayerQueue();
        var options = message.Options ?? new V2PlayerOptions();
        List<int>? shuffle = null;
        if (options.Shuffle is { PlayableIndices.Count: > 0 } shuffleMessage)
        {
            shuffle = shuffleMessage.PlayableIndices.ToList();
        }

        var queue = YnisonQueueOps.Normalize(WithDecodedQueue(DecodeTypedQueue(raw), raw, version, options, shuffle));
        return AddFallbackMeta(queue, message.FallbackMeta);
    }

    public static IReadOnlyList<int>? DecodeShuffleIndices(V2PlayerOptions options)
        => options.Shuffle is { PlayableIndices.Count: > 0 } shuffle ? shuffle.PlayableIndices.ToList() : null;

    public static V2Shuffle? EncodeShuffle(Queue queue)
        => queue.Shuffle is { Count: > 0 } order
            ? new V2Shuffle { PlayableIndices = [.. order] }
            : null;

    public static V2PlayerOptions EncodeOptions(PlaybackState state)
    {
        var baseOptions = state.RawV2State?.Options ?? new V2PlayerOptions();
        var queue = state.Queue;
        if (queue.Type == QueueType.Unknown)
        {
            return baseOptions;
        }

        var repeat = DecodeRepeat(baseOptions.RepeatMode) == queue.RepeatMode
            ? baseOptions.RepeatMode
            : EncodeRepeat(queue.RepeatMode);
        return new V2PlayerOptions
        {
            RepeatMode = repeat,
            Shuffle = EncodeShuffle(queue),
            UnknownFields = baseOptions.UnknownFields,
        };
    }

    public static V2FallbackPlayableMeta EncodeFallbackMeta(PlaybackState state)
    {
        var raw = state.RawV2State?.FallbackMeta;
        var item = state.CurrentItem;
        var title = item?.Title ?? string.Empty;
        var cover = item?.CoverUrl;
        if (raw is not null
            && (state.Queue.Type == QueueType.Unknown
                || (string.Equals(raw.Title, title, StringComparison.Ordinal)
                    && string.Equals(raw.CoverUrl, cover, StringComparison.Ordinal))))
        {
            return raw;
        }

        return new V2FallbackPlayableMeta { Title = title, CoverUrl = cover };
    }

    public static V2PlayerQueue EncodeQueue(Queue queue)
    {
        var baseQueue = queue.RawV2Queue ?? new V2PlayerQueue();
        if (queue.Type == QueueType.Unknown)
        {
            return baseQueue;
        }

        var analytics = YnisonV2SourceCodec.EncodeAnalytics(queue.Analytics, baseQueue.AnalyticsContext);
        var item = queue.Items.Count > 0 ? queue.Items[0] : null;
        if (item is null && YnisonQueueOps.HasRecommendation(queue))
        {
            return SetQueue(baseQueue, analytics, wave: EncodeTracks(queue, baseQueue.WaveQueue));
        }

        if (item is null || queue.Type is QueueType.Empty or QueueType.LocalTracks)
        {
            return SetQueue(baseQueue, analytics, empty: baseQueue.EmptyQueue ?? new V2EmptyQueue());
        }

        if (queue.Type is QueueType.Generative or QueueType.FmRadio)
        {
            return EncodeStream(queue, item, baseQueue, analytics);
        }

        if (queue.Type == QueueType.VideoClips)
        {
            return SetQueue(baseQueue, analytics, video: EncodeClips(queue, baseQueue.VideoWaveQueue));
        }

        return SetQueue(baseQueue, analytics, wave: EncodeTracks(queue, baseQueue.WaveQueue));
    }

    private static V2PlayerQueue SetQueue(
        V2PlayerQueue baseQueue,
        V2AnalyticsContext analytics,
        V2EmptyQueue? empty = null,
        V2WaveQueue? wave = null,
        V2GenerativeQueue? generative = null,
        V2FmRadioQueue? fmRadio = null,
        V2VideoWaveQueue? video = null)
    {
        var sameBranch = (baseQueue.EmptyQueue is not null && empty is not null)
            || (baseQueue.WaveQueue is not null && wave is not null)
            || (baseQueue.GenerativeQueue is not null && generative is not null)
            || (baseQueue.FmRadioQueue is not null && fmRadio is not null)
            || (baseQueue.VideoWaveQueue is not null && video is not null);
        return new V2PlayerQueue
        {
            EmptyQueue = empty,
            WaveQueue = wave,
            GenerativeQueue = generative,
            FmRadioQueue = fmRadio,
            VideoWaveQueue = video,
            AnalyticsContext = analytics,
            UnknownFields = sameBranch ? baseQueue.UnknownFields : null,
        };
    }

    private static V2PlayerQueue EncodeStream(
        Queue queue,
        QueueItem item,
        V2PlayerQueue baseQueue,
        V2AnalyticsContext analytics)
    {
        if (queue.Type == QueueType.Generative)
        {
            var baseGenerative = baseQueue.GenerativeQueue ?? new V2GenerativeQueue();
            return SetQueue(
                baseQueue,
                analytics,
                generative: baseGenerative with
                {
                    Id = queue.Id,
                    Playable = EncodeInfinite(item),
                });
        }

        var baseFm = baseQueue.FmRadioQueue ?? new V2FmRadioQueue();
        return SetQueue(
            baseQueue,
            analytics,
            fmRadio: baseFm with
            {
                Id = queue.Id,
                Playable = EncodeInfinite(item),
            });
    }

    private static V2InfinitePlayable EncodeInfinite(QueueItem item)
    {
        var baseMessage = item.RawV2Playable as V2InfinitePlayable ?? new V2InfinitePlayable();
        return baseMessage with
        {
            Id = item.Id,
            AnalyticsContext = YnisonV2SourceCodec.EncodeAnalytics(item.Analytics, baseMessage.AnalyticsContext),
        };
    }

    private static V2WaveQueue EncodeTracks(Queue queue, V2WaveQueue? raw)
    {
        var baseQueue = raw ?? new V2WaveQueue();
        var table = new YnisonV2TrackSourceTable(baseQueue.TrackSources);
        var playables = queue.Items.Select(item => EncodeTrack(item, table)).ToList();
        var recommended = EncodeRecommended(queue.Wave, table);
        var linked = new List<V2TrackPlayable>(playables);
        if (recommended is not null)
        {
            linked.Add(recommended);
        }

        var used = linked.Select(playable => playable.TrackSourceKey).ToHashSet();
        return baseQueue with
        {
            CurrentPlayableIndex = Math.Max(queue.CurrentIndex, 0),
            LivePlayableIndex = queue.Wave is not null ? Math.Max(queue.LiveIndex, 0) : playables.Count,
            PlayableList = playables,
            WaveEntity = EncodeWave(queue.Wave, baseQueue.WaveEntity, recommended),
            TrackSources = table.GetEntries(used),
        };
    }

    private static V2TrackPlayable? EncodeRecommended(WaveSession? wave, YnisonV2TrackSourceTable table)
    {
        if (wave is null || wave.Recommended.Count == 0 || wave.Recommended[0].BatchId is null)
        {
            return null;
        }

        return EncodeTrack(wave.Recommended[0], table);
    }

    private static V2WaveSession? EncodeWave(
        WaveSession? wave,
        V2WaveSession? raw,
        V2TrackPlayable? recommended)
    {
        if (wave is null)
        {
            return null;
        }

        var baseMessage = raw is not null && string.Equals(raw.SessionId, wave.SessionId, StringComparison.Ordinal)
            ? raw
            : new V2WaveSession();
        return baseMessage with
        {
            SessionId = wave.SessionId,
            Seeds = [.. wave.Seeds],
            NextRecommendedPlayable = recommended,
        };
    }

    private static V2TrackPlayable EncodeTrack(QueueItem item, YnisonV2TrackSourceTable table)
    {
        var raw = item.RawV2Playable as V2TrackPlayable;
        if (raw is not null && table.HasKey(raw.TrackSourceKey) && IsSameTrack(DecodeTrack(raw, table), item))
        {
            return raw;
        }

        var baseMessage = raw ?? new V2TrackPlayable();
        var track = baseMessage.Track ?? new V2Track();
        var source = item.Source ?? new Source();
        var analytics = item.Analytics != new Analytics() ? item.Analytics : source.Analytics;
        var key = table.GetKey(source with { Analytics = analytics });
        return baseMessage with
        {
            Track = track with { Id = item.Id, AlbumId = item.AlbumId },
            BatchId = item.BatchId,
            TrackSourceKey = key,
        };
    }

    private static bool IsSameTrack(QueueItem known, QueueItem item)
        => string.Equals(known.Id, item.Id, StringComparison.Ordinal)
            && string.Equals(known.AlbumId, item.AlbumId, StringComparison.Ordinal)
            && string.Equals(known.BatchId, item.BatchId, StringComparison.Ordinal)
            && string.Equals(YnisonV2SourceCodec.KeyOf(known.Source), YnisonV2SourceCodec.KeyOf(item.Source), StringComparison.Ordinal)
            && known.Analytics == item.Analytics;

    private static V2VideoWaveQueue EncodeClips(Queue queue, V2VideoWaveQueue? raw)
    {
        var baseQueue = raw ?? new V2VideoWaveQueue();
        var table = new YnisonV2ClipSourceTable(baseQueue.VideoClipSources);
        var playables = queue.Items.Select(item => EncodeClip(item, table)).ToList();
        var used = playables.Select(playable => playable.VideoClipSourceKey).ToHashSet();
        return baseQueue with
        {
            Id = queue.Id,
            CurrentPlayableIndex = Math.Max(queue.CurrentIndex, 0),
            PlayableList = playables,
            VideoClipSources = table.GetEntries(used),
        };
    }

    private static V2VideoClipPlayable EncodeClip(QueueItem item, YnisonV2ClipSourceTable table)
    {
        var raw = item.RawV2Playable as V2VideoClipPlayable;
        if (raw is not null && table.HasKey(raw.VideoClipSourceKey))
        {
            var known = DecodeClip(raw, table);
            if (string.Equals(known.Id, item.Id, StringComparison.Ordinal) && known.Analytics == item.Analytics)
            {
                return raw;
            }
        }

        var baseMessage = raw ?? new V2VideoClipPlayable();
        return baseMessage with
        {
            ClipId = item.Id,
            VideoClipSourceKey = table.GetKey(item.Analytics),
        };
    }

    private static Queue DecodeTypedQueue(V2PlayerQueue message)
    {
        if (message.WaveQueue is not null)
        {
            return DecodeTracks(message.WaveQueue);
        }

        if (message.GenerativeQueue is not null)
        {
            var generative = message.GenerativeQueue;
            return new Queue
            {
                Type = QueueType.Generative,
                Items = DecodeInfinite(generative.Playable),
                CurrentIndex = 0,
                Id = generative.Id,
                Source = Source.Generative(generative.Id),
            };
        }

        if (message.FmRadioQueue is not null)
        {
            var fmRadio = message.FmRadioQueue;
            return new Queue
            {
                Type = QueueType.FmRadio,
                Items = DecodeInfinite(fmRadio.Playable),
                CurrentIndex = 0,
                Id = fmRadio.Id,
                Source = Source.FmRadio(fmRadio.Id),
            };
        }

        if (message.VideoWaveQueue is not null)
        {
            var clips = message.VideoWaveQueue;
            var table = new YnisonV2ClipSourceTable(clips.VideoClipSources);
            return new Queue
            {
                Type = QueueType.VideoClips,
                Items = clips.PlayableList.Select(playable => DecodeClip(playable, table)).ToList(),
                CurrentIndex = clips.CurrentPlayableIndex,
                Id = clips.Id,
                Source = Source.VideoClips(clips.Id),
            };
        }

        var isUnknown = message.EmptyQueue is null && message.UnknownFields is { Count: > 0 };
        return new Queue { Type = isUnknown ? QueueType.Unknown : QueueType.Empty };
    }

    private static Queue DecodeTracks(V2WaveQueue message)
    {
        var table = new YnisonV2TrackSourceTable(message.TrackSources);
        var items = message.PlayableList.Select(playable => DecodeTrack(playable, table)).ToList();
        var wave = DecodeWave(message.WaveEntity, table);
        return new Queue
        {
            Type = items.Count > 0 ? QueueType.Tracks : QueueType.Empty,
            Items = items,
            CurrentIndex = message.CurrentPlayableIndex,
            LiveIndex = message.LivePlayableIndex,
            Source = wave is not null ? Source.Wave(wave.Seeds) : GetCommonSource(items),
            Wave = wave,
        };
    }

    private static WaveSession? DecodeWave(V2WaveSession? message, YnisonV2TrackSourceTable table)
    {
        if (message is null)
        {
            return null;
        }

        List<QueueItem> recommended = [];
        if (message.NextRecommendedPlayable is { } nextRecommended)
        {
            recommended.Add(DecodeTrack(nextRecommended, table));
        }

        return new WaveSession(message.SessionId)
        {
            Seeds = [.. message.Seeds],
            Recommended = recommended,
        };
    }

    private static Source? GetCommonSource(List<QueueItem> items)
    {
        if (items.Count == 0)
        {
            return null;
        }

        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in items)
        {
            keys.Add(YnisonV2SourceCodec.KeyOf(item.Source));
        }

        return keys.Count == 1 ? items[0].Source : null;
    }

    private static QueueItem DecodeTrack(V2TrackPlayable message, YnisonV2TrackSourceTable table)
    {
        var source = table.GetSource(message.TrackSourceKey);
        return new QueueItem
        {
            Id = message.Track?.Id ?? string.Empty,
            AlbumId = message.Track?.AlbumId,
            BatchId = message.BatchId,
            Source = YnisonV2SourceCodec.DecodeItemSource(source),
            Analytics = source.Analytics,
            RawV2Playable = message,
        };
    }

    private static List<QueueItem> DecodeInfinite(V2InfinitePlayable? message)
    {
        if (message is null)
        {
            return [];
        }

        return
        [
            new QueueItem
            {
                Id = message.Id,
                Type = ItemType.Infinite,
                Analytics = YnisonV2SourceCodec.DecodeAnalytics(message.AnalyticsContext),
                RawV2Playable = message,
            },
        ];
    }

    private static QueueItem DecodeClip(V2VideoClipPlayable message, YnisonV2ClipSourceTable table)
        => new()
        {
            Id = message.ClipId,
            Type = ItemType.VideoClip,
            Analytics = table.GetAnalytics(message.VideoClipSourceKey),
            RawV2Playable = message,
        };

    private static Queue AddFallbackMeta(Queue queue, V2FallbackPlayableMeta? meta)
    {
        var current = queue.CurrentItem;
        if (current is null || meta is null)
        {
            return queue;
        }

        var item = current with { Title = meta.Title ?? string.Empty, CoverUrl = meta.CoverUrl };
        var items = queue.Items.ToList();
        items[queue.CurrentIndex] = item;
        return queue with { Items = items };
    }

    private static Queue WithDecodedQueue(
        Queue typed,
        V2PlayerQueue raw,
        StateVersion version,
        V2PlayerOptions options,
        IReadOnlyList<int>? shuffle)
        => typed with
        {
            RepeatMode = DecodeRepeat(options.RepeatMode),
            Shuffle = shuffle,
            Analytics = YnisonV2SourceCodec.DecodeAnalytics(raw.AnalyticsContext),
            Version = version,
            RawV2Queue = raw,
        };
}
