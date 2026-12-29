using System.Globalization;

namespace YandexMusic.Ynison;

/// <summary>
/// Converts raw protocol v1 state frames into the protocol-independent playback models.
/// </summary>
internal static partial class YnisonStateMapper
{
    /// <summary>Decodes a raw state frame into the public playback snapshot.</summary>
    /// <param name="raw">The raw frame.</param>
    /// <param name="nowMs">The client clock in Unix milliseconds.</param>
    /// <returns>The playback snapshot.</returns>
    internal static PlaybackState DecodeState(PutYnisonStateResponse raw, long nowMs)
    {
        ArgumentNullException.ThrowIfNull(raw);

        var status = DecodeStatus(raw.PlayerState?.Status, raw.TimestampMs, nowMs);
        var queue = DecodeQueue(raw.PlayerState?.PlayerQueue);
        var devices = raw.Devices.Select(DecodeDevice).ToList();
        var activeId = string.IsNullOrEmpty(raw.ActiveDeviceIdOptional) ? null : raw.ActiveDeviceIdOptional;
        return new PlaybackState
        {
            Queue = queue,
            Status = status,
            Devices = devices,
            ActiveDeviceId = activeId,
            RawResponse = raw,
        };
    }

    /// <summary>Decodes a raw playing status, bringing its position up to the frame timestamp.</summary>
    /// <param name="raw">The raw status, when present.</param>
    /// <param name="frameTimestampMs">The timestamp of the enclosing frame, when non-zero.</param>
    /// <param name="nowMs">The client clock in Unix milliseconds.</param>
    /// <returns>The decoded status.</returns>
    internal static PlaybackStatus DecodeStatus(PlayingStatus? raw, long frameTimestampMs, long nowMs)
    {
        if (raw is null)
        {
            return new PlaybackStatus { TimestampMs = nowMs };
        }

        var version = DecodeVersion(raw.Version);
        var speed = raw.PlaybackSpeed > 0 ? raw.PlaybackSpeed : 1.0;
        var frameTimestamp = frameTimestampMs > 0 ? frameTimestampMs : nowMs;
        var position = raw.ProgressMs;
        if (!raw.Paused && version.TimestampMs > 0 && frameTimestamp > version.TimestampMs)
        {
            position += (long)((frameTimestamp - version.TimestampMs) * speed);
        }

        if (raw.DurationMs > 0)
        {
            position = Math.Min(position, raw.DurationMs);
        }

        return new PlaybackStatus
        {
            PositionMs = Math.Max(0, position),
            DurationMs = raw.DurationMs,
            Paused = raw.Paused,
            Speed = speed,
            TimestampMs = frameTimestamp,
            Version = version,
            RawStatus = raw,
        };
    }

    /// <summary>Decodes a raw device into the public device model.</summary>
    /// <param name="raw">The raw device.</param>
    /// <returns>The decoded device.</returns>
    internal static PlaybackDevice DecodeDevice(Device raw)
    {
        ArgumentNullException.ThrowIfNull(raw);

        var info = raw.Info;
        var capabilities = raw.Capabilities;
        var volume = raw.VolumeInfo is not null ? raw.VolumeInfo.Volume : raw.Volume;
        return new PlaybackDevice
        {
            Id = info?.DeviceId ?? string.Empty,
            Title = info?.Title ?? string.Empty,
            Type = info?.Type ?? DeviceType.Unspecified,
            AppName = info?.AppName ?? string.Empty,
            AppVersion = info?.AppVersion ?? string.Empty,
            CanBePlayer = capabilities?.CanBePlayer ?? false,
            CanBeRemoteController = capabilities?.CanBeRemoteController ?? false,
            CanBeVolumeControlled = (capabilities?.VolumeGranularity ?? 0) > 0,
            Volume = volume,
            IsOffline = raw.IsOffline,
            VolumeVersion = DecodeVersion(raw.VolumeInfo?.Version),
        };
    }

    /// <summary>Converts a raw version to the public version value.</summary>
    /// <param name="version">The raw version, when present.</param>
    /// <returns>The public version, or an empty one.</returns>
    internal static StateVersion DecodeVersion(UpdateVersion? version)
        => version is null
            ? new StateVersion()
            : new StateVersion(
                version.Version == 0 ? string.Empty : version.Version.ToString(CultureInfo.InvariantCulture),
                version.DeviceId ?? string.Empty,
                version.TimestampMs);

    /// <summary>Creates a fresh protocol version stamped by <paramref name="deviceId"/>.</summary>
    /// <param name="deviceId">The device that made the change.</param>
    /// <param name="timestampMs">The change time; defaults to now.</param>
    /// <returns>The version.</returns>
    internal static UpdateVersion NewVersion(string deviceId, long? timestampMs = null)
        => new(
            deviceId,
            Random.Shared.NextInt64(1_000_000_000_000_000_000L),
            timestampMs ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());

    /// <summary>Decodes the raw queue into the public queue model, dropping the preview recommendation.</summary>
    /// <param name="raw">The raw queue, when present.</param>
    /// <returns>The decoded queue.</returns>
    internal static Queue DecodeQueue(PlayerQueue? raw)
    {
        if (raw is null)
        {
            return new Queue();
        }

        var waveQueue = raw.Queue?.WaveQueue;
        var table = new YnisonSourceTable(waveQueue?.EntityOptions?.TrackSources);
        var items = raw.PlayableList.Select(playable => DecodePlayable(playable, table)).ToList();

        var waveSessionId = waveQueue?.EntityOptions?.WaveEntityOptional?.SessionId;
        if (string.IsNullOrEmpty(waveSessionId))
        {
            waveSessionId = raw.AddingOptionsOptional?.RadioOptions?.SessionId;
        }

        WaveSession? wave = null;
        if (waveQueue is not null && !string.IsNullOrEmpty(waveSessionId))
        {
            wave = new WaveSession(waveSessionId!)
            {
                Seeds = waveQueue.EntityOptions?.WaveEntityOptional?.Seeds ?? Array.Empty<string>(),
                Recommended = waveQueue.RecommendedPlayableList.Select(playable => DecodePlayable(playable, table)).ToList(),
            };
        }

        var currentIndex = raw.CurrentPlayableIndex;
        var liveIndex = waveQueue is not null ? waveQueue.LivePlayableIndex : items.Count;

        // Protocol v1 repeats the next recommendation at the end of the playable list; the public
        // model keeps recommendations separate, so drop that preview entry.
        if (wave is { Recommended.Count: > 0 } && items.Count > 0)
        {
            var lastIndex = items.Count - 1;
            if (items[lastIndex].Id == wave.Recommended[0].Id && currentIndex < lastIndex && liveIndex < lastIndex)
            {
                items.RemoveAt(lastIndex);
            }
        }

        var total = items.Count;
        currentIndex = total == 0 ? -1 : Math.Min(Math.Max(currentIndex, -1), total - 1);
        if (total == 0)
        {
            liveIndex = -1;
        }
        else if (wave is not null)
        {
            liveIndex = Math.Min(Math.Max(liveIndex, currentIndex), total - 1);
        }
        else
        {
            liveIndex = total;
        }

        var shuffleRaw = raw.ShuffleOptional?.PlayableIndices;
        var shuffleIndices = shuffleRaw is { Count: > 0 } ? shuffleRaw.Where(index => index >= 0 && index < total).Distinct().ToList() : null;
        if (shuffleIndices is not null && !YnisonQueueOps.IsValidOrder(shuffleIndices, total))
        {
            shuffleIndices = null;
        }

        var type = DecodeQueueType(raw, total);
        var repeat = raw.Options?.RepeatMode ?? RepeatMode.None;
        if (repeat == RepeatMode.Unspecified)
        {
            repeat = RepeatMode.None;
        }

        return new Queue
        {
            Type = type,
            Items = items,
            CurrentIndex = currentIndex,
            LiveIndex = liveIndex,
            RepeatMode = repeat,
            Shuffle = shuffleIndices,
            Id = DecodeQueueId(raw, type),
            Source = DecodeLegacySource(raw),
            Wave = wave,
            Analytics = new Analytics(
                raw.FromOptional ?? string.Empty,
                raw.NavigationIdOptional,
                raw.PlaybackActionIdOptional),
            Version = DecodeVersion(raw.Version),
            RawQueue = raw,
        };
    }

    private static QueueType DecodeQueueType(PlayerQueue raw, int itemCount)
    {
        var queue = raw.Queue;
        if (queue?.GenerativeQueue is not null)
        {
            return QueueType.Generative;
        }

        if (queue?.FmRadioQueue is not null)
        {
            return QueueType.FmRadio;
        }

        if (queue?.VideoWaveQueue is not null)
        {
            return QueueType.VideoClips;
        }

        if (queue?.LocalTracksQueue is not null)
        {
            return QueueType.LocalTracks;
        }

        if (queue is null)
        {
            var legacy = raw.EntityType switch
            {
                QueueEntityType.Generative => QueueType.Generative,
                QueueEntityType.FmRadio => QueueType.FmRadio,
                QueueEntityType.VideoWave => QueueType.VideoClips,
                QueueEntityType.LocalTracks => QueueType.LocalTracks,
                _ => QueueType.Tracks,
            };
            if (legacy != QueueType.Tracks)
            {
                return legacy;
            }
        }

        return itemCount == 0 ? QueueType.Empty : QueueType.Tracks;
    }

    private static string DecodeQueueId(PlayerQueue raw, QueueType type)
    {
        var queue = raw.Queue;
        return type switch
        {
            QueueType.Generative => queue?.GenerativeQueue?.Id ?? raw.EntityId,
            QueueType.FmRadio => queue?.FmRadioQueue?.Id ?? raw.EntityId,
            QueueType.VideoClips => queue?.VideoWaveQueue?.Id ?? raw.EntityId,
            QueueType.LocalTracks => string.Empty,
            _ => string.Empty,
        };
    }

    private static QueueItem DecodePlayable(Playable playable, YnisonSourceTable table)
    {
        var isTrack = playable.TrackInfo is not null;
        var source = isTrack ? table.GetSource(playable.TrackInfo!.TrackSourceKey) : null;
        return new QueueItem
        {
            Id = playable.PlayableId,
            AlbumId = string.IsNullOrEmpty(playable.AlbumIdOptional) ? null : playable.AlbumIdOptional,
            Type = playable.PlayableType switch
            {
                PlayableType.Track => ItemType.Track,
                PlayableType.LocalTrack => ItemType.LocalTrack,
                PlayableType.Infinite => ItemType.Infinite,
                PlayableType.VideoClip => ItemType.VideoClip,
                _ => ItemType.Unspecified,
            },
            Title = playable.Title ?? string.Empty,
            CoverUrl = playable.CoverUrlOptional,
            BatchId = isTrack ? playable.TrackInfo!.BatchIdOptional : null,
            Source = source,
            Analytics = new Analytics(
                playable.From ?? string.Empty,
                playable.NavigationIdOptional,
                playable.PlaybackActionIdOptional),
            RawPlayable = playable,
        };
    }

    private static Source? DecodeLegacySource(PlayerQueue raw)
    {
        var context = (SourceContext)(int)raw.EntityContext;
        return raw.EntityType switch
        {
            QueueEntityType.Album => new Source { Type = SourceType.Album, Id = raw.EntityId, FilterId = raw.FilterOptional, Context = context },
            QueueEntityType.Playlist => new Source { Type = SourceType.Playlist, Id = raw.EntityId, FilterId = raw.FilterOptional, Context = context },
            QueueEntityType.Artist => new Source { Type = SourceType.Artist, Id = raw.EntityId, FilterId = raw.FilterOptional, Context = context },
            QueueEntityType.Radio => new Source
            {
                Type = SourceType.Wave,
                Seeds = string.IsNullOrEmpty(raw.EntityId) ? Array.Empty<string>() : new[] { raw.EntityId },
                FilterId = raw.FilterOptional,
                Context = context,
            },
            QueueEntityType.Generative => new Source { Type = SourceType.Generative, Id = raw.EntityId, Context = context },
            QueueEntityType.FmRadio => new Source { Type = SourceType.FmRadio, Id = raw.EntityId, Context = context },
            QueueEntityType.VideoWave => new Source { Type = SourceType.VideoClips, Id = raw.EntityId, Context = context },
            _ => null,
        };
    }

}
