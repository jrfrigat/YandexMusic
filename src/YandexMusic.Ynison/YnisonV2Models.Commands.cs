#pragma warning disable CA2227 // JSON extension data is populated by the serializer.
using System.Text.Json;
using System.Text.Json.Serialization;

namespace YandexMusic.Ynison;

internal sealed record V2PlayerStateCommand
{
    public V2PlayingStatus? UpdatePlayingStatus { get; init; }

    public V2PlayerOptions? UpdateOptions { get; init; }

    public V2PlayerState? UpdateState { get; init; }

    public V2PlayerStateVersion? Version { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2PlayerCommand
{
    public V2PlayCommand? Play { get; init; }

    public V2PauseCommand? Pause { get; init; }

    public V2NextCommand? Next { get; init; }

    public V2PrevCommand? Prev { get; init; }

    public V2SeekCommand? Seek { get; init; }

    public V2PlayItemCommand? PlayItem { get; init; }

    public V2SetRepeatModeCommand? SetRepeatMode { get; init; }

    public V2SetShuffleModeCommand? SetShuffleMode { get; init; }

    public V2SetPlaybackSpeedCommand? SetPlaybackSpeed { get; init; }

    public V2AddTracksToQueueCommand? AddTracksToQueue { get; init; }

    public V2MovePlayableInQueueCommand? MoveInQueue { get; init; }

    public V2RemovePlayableFromQueueCommand? RemoveFromQueue { get; init; }

    public V2PerformPlaybackRequestCommand? PerformPlaybackRequest { get; init; }

    public string ExpectedRevision { get; init; } = string.Empty;

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2PlayCommand
{
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2PauseCommand
{
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2NextCommand
{
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2PrevCommand
{
    public bool Force { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2SeekCommand
{
    [JsonConverter(typeof(V2Int64Converter))]
    public long PositionMs { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2PlayItemCommand
{
    [JsonConverter(typeof(V2UInt32Converter))]
    public int Index { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2SetRepeatModeCommand
{
    [JsonConverter(typeof(V2EnumConverter))]
    public string RepeatMode { get; init; } = "REPEAT_MODE_NONE_BY_DEFAULT";

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2SetShuffleModeCommand
{
    [JsonConverter(typeof(V2EnumConverter))]
    public string ShuffleMode { get; init; } = "SHUFFLE_MODE_OFF_BY_DEFAULT";

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2SetPlaybackSpeedCommand
{
    [JsonConverter(typeof(V2DoubleConverter))]
    public double Speed { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2AddTracksToQueueCommand
{
    public List<V2Track> Tracks { get; init; } = [];

    [JsonConverter(typeof(V2NullableUInt32Converter))]
    public int? InsertIndex { get; init; }

    public V2TrackSource? TrackSource { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2MovePlayableInQueueCommand
{
    [JsonConverter(typeof(V2UInt32Converter))]
    public int SourceIndex { get; init; }

    [JsonConverter(typeof(V2UInt32Converter))]
    public int DestinationIndex { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2RemovePlayableFromQueueCommand
{
    [JsonConverter(typeof(V2UInt32ListConverter))]
    public List<int> Indices { get; init; } = [];

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2PerformPlaybackRequestCommand
{
    public V2PlayAlbumRequest? PlayAlbum { get; init; }

    public V2PlayPlaylistRequest? PlayPlaylist { get; init; }

    public V2PlayArtistRequest? PlayArtist { get; init; }

    public V2PlayWaveRequest? PlayWave { get; init; }

    public V2PlayGenerativeRequest? PlayGenerative { get; init; }

    public V2PlayVideoClipsRequest? PlayVideoClips { get; init; }

    public V2PlayFmRadioRequest? PlayFmRadio { get; init; }

    public V2AnalyticsContext? AnalyticsContext { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2PlayAlbumRequest
{
    public V2Album? Album { get; init; }

    public V2PhonotekaStartOptions? StartOptions { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2PlayPlaylistRequest
{
    public V2Playlist? Playlist { get; init; }

    public V2PhonotekaStartOptions? StartOptions { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2PlayArtistRequest
{
    public V2Artist? Artist { get; init; }

    public V2PhonotekaStartOptions? StartOptions { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2PhonotekaStartOptions
{
    [JsonConverter(typeof(V2NullableUInt32Converter))]
    public int? InitialIndex { get; init; }

    [JsonConverter(typeof(V2NullableInt64Converter))]
    public long? InitialPositionMs { get; init; }

    [JsonConverter(typeof(V2EnumConverter))]
    public string RepeatMode { get; init; } = "REPEAT_MODE_NONE_BY_DEFAULT";

    [JsonConverter(typeof(V2EnumConverter))]
    public string ShuffleMode { get; init; } = "SHUFFLE_MODE_OFF_BY_DEFAULT";

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2PlayWaveRequest
{
    public List<string> Seeds { get; init; } = [];

    public List<V2Track> PlayableList { get; init; } = [];

    public List<V2Track> RecommendedPlayables { get; init; } = [];

    public V2StartFromIndex? StartFromIndex { get; init; }

    public V2StartFromLastPlayable? StartFromLastPlayable { get; init; }

    public V2StartFromRecommendedTrack? StartFromRecommendedTrack { get; init; }

    [JsonConverter(typeof(V2EnumConverter))]
    public string RepeatMode { get; init; } = "REPEAT_MODE_NONE_BY_DEFAULT";

    [JsonConverter(typeof(V2EnumConverter))]
    public string ShuffleMode { get; init; } = "SHUFFLE_MODE_OFF_BY_DEFAULT";

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2StartFromIndex
{
    [JsonConverter(typeof(V2UInt32Converter))]
    public int InitialIndex { get; init; }

    [JsonConverter(typeof(V2UInt32Converter))]
    public int LiveIndex { get; init; }

    [JsonConverter(typeof(V2NullableInt64Converter))]
    public long? InitialPositionMs { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2StartFromLastPlayable
{
    [JsonConverter(typeof(V2NullableInt64Converter))]
    public long? InitialPositionMs { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2StartFromRecommendedTrack
{
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2PlayGenerativeRequest
{
    public string StreamName { get; init; } = string.Empty;

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2PlayVideoClipsRequest
{
    public string QueueKind { get; init; } = string.Empty;

    public List<string> VideoClipIds { get; init; } = [];

    [JsonConverter(typeof(V2NullableUInt32Converter))]
    public int? InitialIndex { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2PlayFmRadioRequest
{
    public string StreamSlug { get; init; } = string.Empty;

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}
#pragma warning restore CA2227
