#pragma warning disable CA2227 // JSON extension data is populated by the serializer.
using System.Text.Json;
using System.Text.Json.Serialization;

namespace YandexMusic.Ynison;

internal sealed record V2PlayerQueue
{
    public V2EmptyQueue? EmptyQueue { get; init; }

    public V2WaveQueue? WaveQueue { get; init; }

    public V2GenerativeQueue? GenerativeQueue { get; init; }

    public V2FmRadioQueue? FmRadioQueue { get; init; }

    public V2VideoWaveQueue? VideoWaveQueue { get; init; }

    public V2AnalyticsContext? AnalyticsContext { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2EmptyQueue
{
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2WaveQueue
{
    [JsonConverter(typeof(V2UInt32Converter))]
    public int CurrentPlayableIndex { get; init; }

    [JsonConverter(typeof(V2UInt32Converter))]
    public int LivePlayableIndex { get; init; }

    public List<V2TrackPlayable> PlayableList { get; init; } = [];

    public V2WaveSession? WaveEntity { get; init; }

    public List<V2TrackSourceWithKey> TrackSources { get; init; } = [];

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2GenerativeQueue
{
    public string Id { get; init; } = string.Empty;

    public V2InfinitePlayable? Playable { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2FmRadioQueue
{
    public string Id { get; init; } = string.Empty;

    public V2InfinitePlayable? Playable { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2InfinitePlayable
{
    public string Id { get; init; } = string.Empty;

    public V2AnalyticsContext? AnalyticsContext { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2Track
{
    public string Id { get; init; } = string.Empty;

    public string? AlbumId { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2TrackPlayable
{
    public V2Track? Track { get; init; }

    public string? BatchId { get; init; }

    [JsonConverter(typeof(V2UInt32Converter))]
    public int TrackSourceKey { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2WaveSession
{
    public string SessionId { get; init; } = string.Empty;

    public List<string> Seeds { get; init; } = [];

    public V2TrackPlayable? NextRecommendedPlayable { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2TrackSourceWithKey
{
    [JsonConverter(typeof(V2UInt32Converter))]
    public int Key { get; init; }

    public V2TrackSource? TrackSource { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2TrackSource
{
    public V2WaveSource? WaveSource { get; init; }

    public V2PhonotekaSource? PhonotekaSource { get; init; }

    public V2AnalyticsContext? AnalyticsContext { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2WaveSource
{
    [JsonConverter(typeof(V2EnumConverter))]
    public string SourceType { get; init; } = "ONLINE_BY_DEFAULT";

    public List<string> Seeds { get; init; } = [];

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2PhonotekaSource
{
    public V2Artist? Artist { get; init; }

    public V2Playlist? Playlist { get; init; }

    public V2Album? Album { get; init; }

    public V2SourceTrack? SourceTrack { get; init; }

    [JsonConverter(typeof(V2EnumConverter))]
    public string EntityContext { get; init; } = "BASED_ON_ENTITY_BY_DEFAULT";

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2Artist
{
    public string Id { get; init; } = string.Empty;

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2Playlist
{
    public string Id { get; init; } = string.Empty;

    public string? Filter { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2Album
{
    public string Id { get; init; } = string.Empty;

    [JsonConverter(typeof(V2EnumConverter))]
    public string Type { get; init; } = "ALBUM_TYPE_UNKNOWN";

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2SourceTrack
{
    public string Id { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2AnalyticsContext
{
    public string From { get; init; } = string.Empty;

    public string? NavigationId { get; init; }

    public string? PlaybackActionId { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2VideoWaveQueue
{
    [JsonConverter(typeof(V2UInt32Converter))]
    public int CurrentPlayableIndex { get; init; }

    public string Id { get; init; } = string.Empty;

    public List<V2VideoClipPlayable> PlayableList { get; init; } = [];

    public List<V2VideoClipSourceWithKey> VideoClipSources { get; init; } = [];

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2VideoClipPlayable
{
    public string ClipId { get; init; } = string.Empty;

    [JsonConverter(typeof(V2UInt32Converter))]
    public int VideoClipSourceKey { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2VideoClipSourceWithKey
{
    [JsonConverter(typeof(V2UInt32Converter))]
    public int Key { get; init; }

    public V2VideoClipSource? VideoClipSource { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2VideoClipSource
{
    [JsonConverter(typeof(V2EnumConverter))]
    public string RecommendationType { get; init; } = "UNSPECIFIED";

    public V2AnalyticsContext? AnalyticsContext { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}
#pragma warning restore CA2227
