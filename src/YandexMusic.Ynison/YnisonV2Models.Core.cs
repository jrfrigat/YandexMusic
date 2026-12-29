#pragma warning disable CA2227 // JSON extension data is populated by the serializer.
using System.Text.Json;
using System.Text.Json.Serialization;

namespace YandexMusic.Ynison;

internal sealed record V2PutYnisonStateRequest
{
    public V2ConnectCommand? ConnectCommand { get; init; }

    public V2PlayerStateCommand? PlayerStateCommand { get; init; }

    public V2PlayerCommand? PlayerCommand { get; init; }

    public V2VolumeCommand? VolumeCommand { get; init; }

    public V2ActiveDeviceCommand? ActiveDeviceCommand { get; init; }

    public V2SessionParamsCommand? SessionParamsCommand { get; init; }

    public string Rid { get; init; } = string.Empty;

    [JsonConverter(typeof(V2EnumConverter))]
    public string ActivityInterceptionType { get; init; } = "DO_NOT_INTERCEPT_BY_DEFAULT";

    public V2ApiVersion? TargetApiVersion { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2PutYnisonStateResponse
{
    public V2FullState? FullState { get; init; }

    public V2PlayerCommand? ForwardedPlayerCommand { get; init; }

    public V2PlayerStateCommand? ForwardedPlayerStateCommand { get; init; }

    public V2DeviceStatesUpdate? DeviceStatesUpdate { get; init; }

    public V2ActiveDeviceUpdate? ActiveDeviceUpdate { get; init; }

    public string Rid { get; init; } = string.Empty;

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2ApiVersion
{
    public string Version { get; init; } = string.Empty;

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2ConnectCommand
{
    public V2PlayerStateSnapshot? PlayerStateSnapshot { get; init; }

    public V2DeviceSnapshot? DeviceSnapshot { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2DeviceSnapshot
{
    public V2DeviceInfo? Info { get; init; }

    public V2DeviceCapabilities? Capabilities { get; init; }

    public V2DeviceVolume? VolumeInfo { get; init; }

    [JsonConverter(typeof(V2EnumConverter))]
    public string ConnectionType { get; init; } = "UNSPECIFIED_TYPE";

    public bool IsCurrentlyActive { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2DeviceInfo
{
    public string DeviceId { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    [JsonConverter(typeof(V2EnumConverter))]
    public string Type { get; init; } = "UNSPECIFIED";

    public string AppName { get; init; } = string.Empty;

    public string AppVersion { get; init; } = string.Empty;

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2DeviceCapabilities
{
    public bool CanBePlayer { get; init; }

    public bool CanBeRemoteController { get; init; }

    public bool CanBeVolumeControlled { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2DeviceVolume
{
    [JsonConverter(typeof(V2DoubleConverter))]
    public double Volume { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2FullState
{
    public V2PlayerStateSnapshot? PlayerState { get; init; }

    public List<V2Device> Devices { get; init; } = [];

    public string? ActiveDeviceId { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2ActiveDeviceUpdate
{
    public V2FullState? FullState { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2DeviceStatesUpdate
{
    public List<V2Device> Devices { get; init; } = [];

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2Device
{
    public V2DeviceInfo? Info { get; init; }

    public V2DeviceCapabilities? Capabilities { get; init; }

    public V2Session? Session { get; init; }

    public bool IsOffline { get; init; }

    public V2DeviceVolume? VolumeInfo { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2Session
{
    [JsonConverter(typeof(V2Int64Converter))]
    public long Id { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2ActiveDeviceCommand
{
    public string? DeviceId { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2VolumeCommand
{
    public string DeviceId { get; init; } = string.Empty;

    public V2DeviceVolume? VolumeInfo { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2SessionParamsCommand
{
    public bool MuteEventsIfPassive { get; init; }

    [JsonConverter(typeof(V2EnumConverter))]
    public string ConnectionType { get; init; } = "UNSPECIFIED_TYPE";

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2PlayerStateSnapshot
{
    public V2PlayerState? State { get; init; }

    public V2PlayerStateVersion? Version { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2PlayerStateVersion
{
    public string Revision { get; init; } = string.Empty;

    [JsonConverter(typeof(V2Int64Converter))]
    public long ActionTimestampMs { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2PlayerState
{
    public V2PlayingStatus? PlayingStatus { get; init; }

    public V2PlayerQueue? Queue { get; init; }

    public V2PlayerOptions? Options { get; init; }

    public V2FallbackPlayableMeta? FallbackMeta { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2PlayingStatus
{
    [JsonConverter(typeof(V2Int64Converter))]
    public long ProgressMs { get; init; }

    [JsonConverter(typeof(V2Int64Converter))]
    public long DurationMs { get; init; }

    public bool Paused { get; init; }

    [JsonConverter(typeof(V2DoubleConverter))]
    public double PlaybackSpeed { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2PlayerOptions
{
    [JsonConverter(typeof(V2EnumConverter))]
    public string RepeatMode { get; init; } = "REPEAT_MODE_NONE_BY_DEFAULT";

    public V2Shuffle? Shuffle { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2Shuffle
{
    [JsonConverter(typeof(V2UInt32ListConverter))]
    public List<int> PlayableIndices { get; init; } = [];

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}

internal sealed record V2FallbackPlayableMeta
{
    public string Title { get; init; } = string.Empty;

    public string? CoverUrl { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? UnknownFields { get; set; }
}
#pragma warning restore CA2227
