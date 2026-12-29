using YandexMusic.Exceptions;

namespace YandexMusic.Ynison;

/// <summary>A decoded performer request command.</summary>
/// <param name="Source">The source to start.</param>
/// <param name="Options">The start options.</param>
internal sealed record V2StartCommandData(Source Source, StartOptions Options);

/// <summary>A decoded add-tracks command.</summary>
/// <param name="Items">The tracks to add.</param>
/// <param name="InsertIndex">The insertion index, when present.</param>
/// <param name="Source">The source assigned to the added items.</param>
internal sealed record V2AddTracksData(IReadOnlyList<QueueItem> Items, int? InsertIndex, Source? Source);

/// <summary>Command encoding and decoding for protocol v2.</summary>
internal static class YnisonV2CommandCodec
{
    public static V2PlayerCommand CreatePlay() => new() { Play = new V2PlayCommand() };

    public static V2PlayerCommand CreatePause() => new() { Pause = new V2PauseCommand() };

    public static V2PlayerCommand CreateNext() => new() { Next = new V2NextCommand() };

    public static V2PlayerCommand CreatePrevious(bool force) => new() { Prev = new V2PrevCommand { Force = force } };

    public static V2PlayerCommand CreateSeek(long positionMs)
        => new() { Seek = new V2SeekCommand { PositionMs = Math.Max(0, positionMs) } };

    public static V2PlayerCommand CreatePlayIndex(int index)
        => new() { PlayItem = new V2PlayItemCommand { Index = index } };

    public static V2PlayerCommand CreateSetRepeat(RepeatMode mode)
        => new()
        {
            SetRepeatMode = new V2SetRepeatModeCommand { RepeatMode = YnisonV2QueueCodec.EncodeRepeat(mode) },
        };

    public static V2PlayerCommand CreateSetShuffle(bool enabled)
        => new()
        {
            SetShuffleMode = new V2SetShuffleModeCommand
            {
                ShuffleMode = YnisonV2QueueCodec.EncodeShuffleMode(enabled),
            },
        };

    public static V2PlayerCommand CreateSetSpeed(double speed)
        => new() { SetPlaybackSpeed = new V2SetPlaybackSpeedCommand { Speed = speed } };

    public static V2PlayerCommand CreateAddTracks(
        IReadOnlyList<QueueItem> items,
        int? at,
        Source? defaultSource)
    {
        var sources = new List<Source>();
        var sourceKeys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in items)
        {
            var source = GetSource(item, defaultSource);
            if (sourceKeys.Add(YnisonV2SourceCodec.KeyOf(source)))
            {
                sources.Add(source);
            }
        }

        if (sources.Count > 1)
        {
            throw new YandexMusicYnisonUnsupportedException(
                "Protocol v2 adds tracks from one source at a time.");
        }

        var sourceForCommand = sources.Count > 0 ? sources[0] : new Source();
        return new V2PlayerCommand
        {
            AddTracksToQueue = new V2AddTracksToQueueCommand
            {
                Tracks = items.Select(item => new V2Track { Id = item.Id, AlbumId = item.AlbumId }).ToList(),
                InsertIndex = at,
                TrackSource = YnisonV2SourceCodec.EncodeSource(sourceForCommand),
            },
        };
    }

    public static V2PlayerCommand CreateMove(int fromIndex, int toIndex)
        => new()
        {
            MoveInQueue = new V2MovePlayableInQueueCommand
            {
                SourceIndex = fromIndex,
                DestinationIndex = toIndex,
            },
        };

    public static V2PlayerCommand CreateRemove(IEnumerable<int> indices)
        => new()
        {
            RemoveFromQueue = new V2RemovePlayableFromQueueCommand
            {
                Indices = indices.Distinct().OrderBy(index => index).ToList(),
            },
        };

    public static V2PlayerCommand CreateStart(Source source, StartOptions? options = null)
        => new()
        {
            PerformPlaybackRequest = EncodePerformPlaybackRequest(source, options ?? new StartOptions()),
        };

    public static V2PerformPlaybackRequestCommand EncodePerformPlaybackRequest(Source source, StartOptions options)
    {
        var phonoteka = YnisonV2SourceCodec.EncodePhonoteka(source);
        var analytics = YnisonV2SourceCodec.EncodeAnalytics(source.Analytics);
        switch (source.Type)
        {
            case SourceType.Album:
                return new V2PerformPlaybackRequestCommand
                {
                    PlayAlbum = new V2PlayAlbumRequest
                    {
                        Album = phonoteka.Album ?? new V2Album { Id = source.Id },
                        StartOptions = EncodeStartOptions(options),
                    },
                    AnalyticsContext = analytics,
                };
            case SourceType.Playlist:
                return new V2PerformPlaybackRequestCommand
                {
                    PlayPlaylist = new V2PlayPlaylistRequest
                    {
                        Playlist = phonoteka.Playlist ?? new V2Playlist { Id = source.Id, Filter = source.FilterId },
                        StartOptions = EncodeStartOptions(options),
                    },
                    AnalyticsContext = analytics,
                };
            case SourceType.Artist:
                return new V2PerformPlaybackRequestCommand
                {
                    PlayArtist = new V2PlayArtistRequest
                    {
                        Artist = phonoteka.Artist ?? new V2Artist { Id = source.Id },
                        StartOptions = EncodeStartOptions(options),
                    },
                    AnalyticsContext = analytics,
                };
            case SourceType.Wave:
                return new V2PerformPlaybackRequestCommand
                {
                    PlayWave = EncodeWaveRequest(source, options),
                    AnalyticsContext = analytics,
                };
            case SourceType.Generative:
                return new V2PerformPlaybackRequestCommand
                {
                    PlayGenerative = new V2PlayGenerativeRequest { StreamName = source.Id },
                    AnalyticsContext = analytics,
                };
            case SourceType.VideoClips:
                return new V2PerformPlaybackRequestCommand
                {
                    PlayVideoClips = new V2PlayVideoClipsRequest
                    {
                        QueueKind = source.Id,
                        VideoClipIds = options.Items.Select(item => item.Id).ToList(),
                        InitialIndex = options.Index,
                    },
                    AnalyticsContext = analytics,
                };
            case SourceType.FmRadio:
                return new V2PerformPlaybackRequestCommand
                {
                    PlayFmRadio = new V2PlayFmRadioRequest { StreamSlug = source.Id },
                    AnalyticsContext = analytics,
                };
            default:
                throw new YandexMusicYnisonUnsupportedException(
                    $"Protocol v2 cannot start a source of type {source.Type}.");
        }
    }

    public static V2StartCommandData DecodePerformPlaybackRequest(V2PerformPlaybackRequestCommand message)
    {
        var analytics = YnisonV2SourceCodec.DecodeAnalytics(message.AnalyticsContext);
        V2StartCommandData? result = null;
        if (message.PlayAlbum is { } playAlbum)
        {
            var album = playAlbum.Album ?? new V2Album();
            result = new V2StartCommandData(
                DecodePhonoteka(new V2PhonotekaSource { Album = album }),
                DecodeStartOptions(playAlbum.StartOptions));
        }
        else if (message.PlayPlaylist is { } playPlaylist)
        {
            var playlist = playPlaylist.Playlist ?? new V2Playlist();
            result = new V2StartCommandData(
                DecodePhonoteka(new V2PhonotekaSource { Playlist = playlist }),
                DecodeStartOptions(playPlaylist.StartOptions));
        }
        else if (message.PlayArtist is { } playArtist)
        {
            var artist = playArtist.Artist ?? new V2Artist();
            result = new V2StartCommandData(
                DecodePhonoteka(new V2PhonotekaSource { Artist = artist }),
                DecodeStartOptions(playArtist.StartOptions));
        }
        else if (message.PlayWave is { } playWave)
        {
            result = new V2StartCommandData(
                Source.Wave(playWave.Seeds),
                DecodeWaveOptions(playWave));
        }
        else if (message.PlayGenerative is { } playGenerative)
        {
            result = new V2StartCommandData(
                Source.Generative(playGenerative.StreamName),
                new StartOptions());
        }
        else if (message.PlayVideoClips is { } playVideoClips)
        {
            result = new V2StartCommandData(
                Source.VideoClips(playVideoClips.QueueKind),
                new StartOptions
                {
                    Index = playVideoClips.InitialIndex,
                    Items = playVideoClips.VideoClipIds
                        .Select(id => new QueueItem { Id = id, Type = ItemType.VideoClip })
                        .ToList(),
                });
        }
        else if (message.PlayFmRadio is { } playFmRadio)
        {
            result = new V2StartCommandData(
                Source.FmRadio(playFmRadio.StreamSlug),
                new StartOptions());
        }

        if (result is null)
        {
            throw new YandexMusicYnisonUnsupportedException(
                "Unknown Ynison v2 playback request: perform_playback_request");
        }

        return result with { Source = result.Source with { Analytics = analytics } };
    }

    public static V2AddTracksData DecodeAddTracks(V2AddTracksToQueueCommand message)
    {
        var source = YnisonV2SourceCodec.DecodeSource(message.TrackSource);
        var items = message.Tracks
            .Select(track => new QueueItem
            {
                Id = track.Id ?? string.Empty,
                AlbumId = track.AlbumId,
                Analytics = source.Analytics,
            })
            .ToList();
        return new V2AddTracksData(items, message.InsertIndex, YnisonV2SourceCodec.DecodeItemSource(source));
    }

    public static bool IsKnownRepeat(string? value)
    {
        if (string.Equals(value, "REPEAT_MODE_NONE_BY_DEFAULT", StringComparison.Ordinal)
            || string.Equals(value, "REPEAT_MODE_ONE", StringComparison.Ordinal)
            || string.Equals(value, "REPEAT_MODE_ALL", StringComparison.Ordinal))
        {
            return true;
        }

        return YnisonV2Wire.TryEnumNumber(value, out var number) && number is 0 or 1 or 2;
    }

    public static bool IsKnownShuffle(string? value)
    {
        if (string.Equals(value, "SHUFFLE_MODE_OFF_BY_DEFAULT", StringComparison.Ordinal)
            || string.Equals(value, "SHUFFLE_MODE_ON", StringComparison.Ordinal))
        {
            return true;
        }

        return YnisonV2Wire.TryEnumNumber(value, out var number) && number is 0 or 1;
    }

    public static string DescribeCommand(V2PlayerCommand command)
    {
        var names = new List<string>();
        AddName(names, command.Play, "play");
        AddName(names, command.Pause, "pause");
        AddName(names, command.Next, "next");
        AddName(names, command.Prev, "prev");
        AddName(names, command.Seek, "seek");
        AddName(names, command.PlayItem, "play_item");
        AddName(names, command.SetRepeatMode, "set_repeat_mode");
        AddName(names, command.SetShuffleMode, "set_shuffle_mode");
        AddName(names, command.SetPlaybackSpeed, "set_playback_speed");
        AddName(names, command.AddTracksToQueue, "add_tracks_to_queue");
        AddName(names, command.MoveInQueue, "move_in_queue");
        AddName(names, command.RemoveFromQueue, "remove_from_queue");
        AddName(names, command.PerformPlaybackRequest, "perform_playback_request");
        if (command.UnknownFields is not null)
        {
            foreach (var key in command.UnknownFields.Keys)
            {
                if (!string.Equals(key, "expected_revision", StringComparison.Ordinal))
                {
                    names.Add(key);
                }
            }
        }

        names.Sort(StringComparer.Ordinal);
        return names.Count == 0 ? "unknown" : string.Join(", ", names);
    }

    private static void AddName(List<string> names, object? branch, string name)
    {
        if (branch is not null)
        {
            names.Add(name);
        }
    }

    private static Source GetSource(QueueItem item, Source? defaultSource)
    {
        var source = item.WithSource(defaultSource).Source;
        if (source is null)
        {
            return new Source { Analytics = item.Analytics };
        }

        return item.Analytics != new Analytics() ? source with { Analytics = item.Analytics } : source;
    }

    private static V2PhonotekaStartOptions EncodeStartOptions(StartOptions options)
        => new()
        {
            InitialIndex = options.Index,
            InitialPositionMs = options.PositionMs > 0 ? options.PositionMs : null,
            RepeatMode = YnisonV2QueueCodec.EncodeRepeat(options.RepeatMode),
            ShuffleMode = YnisonV2QueueCodec.EncodeShuffleMode(options.Shuffle),
        };

    private static StartOptions DecodeStartOptions(V2PhonotekaStartOptions? message)
    {
        if (message is null)
        {
            return new StartOptions();
        }

        return new StartOptions
        {
            Index = message.InitialIndex,
            PositionMs = message.InitialPositionMs ?? 0,
            RepeatMode = YnisonV2QueueCodec.DecodeRepeat(message.RepeatMode),
            Shuffle = YnisonV2QueueCodec.DecodeShuffle(message.ShuffleMode),
        };
    }

    private static V2PlayWaveRequest EncodeWaveRequest(Source source, StartOptions options)
    {
        var request = new V2PlayWaveRequest
        {
            Seeds = [.. source.Seeds],
            PlayableList = options.Items.Select(EncodeTrack).ToList(),
            RecommendedPlayables = options.Recommended.Select(EncodeTrack).ToList(),
            RepeatMode = YnisonV2QueueCodec.EncodeRepeat(options.RepeatMode),
            ShuffleMode = YnisonV2QueueCodec.EncodeShuffleMode(options.Shuffle),
        };
        var isFromKnown = options.Index is null && options.Recommended.Count > 0;
        if (options.FromRecommendation || options.Items.Count == 0 || isFromKnown)
        {
            return request with { StartFromRecommendedTrack = new V2StartFromRecommendedTrack() };
        }

        if (options.Index is null)
        {
            return request with
            {
                StartFromLastPlayable = new V2StartFromLastPlayable
                {
                    InitialPositionMs = options.PositionMs > 0 ? options.PositionMs : null,
                },
            };
        }

        return request with
        {
            StartFromIndex = new V2StartFromIndex
            {
                InitialIndex = Math.Max(0, options.Index.Value),
                LiveIndex = Math.Max(0, options.LiveIndex ?? options.Index.Value),
                InitialPositionMs = options.PositionMs > 0 ? options.PositionMs : null,
            },
        };
    }

    private static StartOptions DecodeWaveOptions(V2PlayWaveRequest message)
    {
        int? index = null;
        long position = 0;
        if (message.StartFromIndex is not null)
        {
            index = message.StartFromIndex.InitialIndex;
            position = message.StartFromIndex.InitialPositionMs ?? 0;
        }
        else if (message.StartFromLastPlayable is not null)
        {
            index = message.PlayableList.Count > 0 ? message.PlayableList.Count - 1 : null;
            position = message.StartFromLastPlayable.InitialPositionMs ?? 0;
        }

        var startFromIndex = message.StartFromIndex;
        var liveIndex = startFromIndex is not null && startFromIndex.LiveIndex != startFromIndex.InitialIndex
            ? startFromIndex.LiveIndex
            : (int?)null;
        return new StartOptions
        {
            Index = index,
            PositionMs = position,
            RepeatMode = YnisonV2QueueCodec.DecodeRepeat(message.RepeatMode),
            Shuffle = YnisonV2QueueCodec.DecodeShuffle(message.ShuffleMode),
            Items = message.PlayableList.Select(DecodeTrack).ToList(),
            Recommended = message.RecommendedPlayables.Select(DecodeTrack).ToList(),
            LiveIndex = liveIndex,
            FromRecommendation = message.StartFromRecommendedTrack is not null,
        };
    }

    private static V2Track EncodeTrack(QueueItem item) => new() { Id = item.Id, AlbumId = item.AlbumId };

    private static QueueItem DecodeTrack(V2Track track)
        => new() { Id = track.Id ?? string.Empty, AlbumId = track.AlbumId };

    private static Source DecodePhonoteka(V2PhonotekaSource message)
        => YnisonV2SourceCodec.DecodeSource(new V2TrackSource { PhonotekaSource = message });
}
