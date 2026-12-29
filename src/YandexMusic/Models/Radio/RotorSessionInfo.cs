using System.Text.Json.Serialization;

namespace YandexMusic.Models.Radio;

/// <summary>Detailed state of an existing radio session: its seeds, mode flags and timestamps.</summary>
public sealed class RotorSessionInfo
{
    /// <summary>The session identifier.</summary>
    public string? Id { get; init; }

    /// <summary>The session kind reported by the server.</summary>
    [JsonPropertyName("sessionType")]
    public string? SessionType { get; init; }

    /// <summary>The seeds the session was requested with.</summary>
    [JsonPropertyName("originalSeeds")]
    public IReadOnlyList<string>? OriginalSeeds { get; init; }

    /// <summary>The seeds the server actually accepted.</summary>
    [JsonPropertyName("acceptedSeeds")]
    public IReadOnlyList<string>? AcceptedSeeds { get; init; }

    /// <summary>The seed describing the session, when reported.</summary>
    [JsonPropertyName("descriptionSeed")]
    public string? DescriptionSeed { get; init; }

    /// <summary>The wave model behind the session; sent only when the request asks for it.</summary>
    public Wave? Wave { get; init; }

    /// <summary>Whether the session has ended.</summary>
    public bool? Terminated { get; init; }

    /// <summary>Whether the session was opened in incognito mode, so plays do not affect recommendations.</summary>
    public bool? Incognito { get; init; }

    /// <summary>Whether the session is in children's mode.</summary>
    public bool? Child { get; init; }

    /// <summary>Whether explicit tracks are allowed in the session.</summary>
    [JsonPropertyName("allowExplicit")]
    public bool? AllowExplicit { get; init; }

    /// <summary>When the session was created, in ISO 8601 form.</summary>
    [JsonPropertyName("createdAt")]
    public string? CreatedAt { get; init; }

    /// <summary>When the session was last accessed, in ISO 8601 form.</summary>
    [JsonPropertyName("lastAccess")]
    public string? LastAccess { get; init; }
}

/// <summary>
/// The server's advice for the on-device smart cache: which tracks to keep and which to remove,
/// together with their preferred download windows.
/// </summary>
public sealed class RotorCacheRecommendation
{
    /// <summary>The identifiers of the tracks to cache.</summary>
    [JsonPropertyName("tracksToAdd")]
    public IReadOnlyList<string>? TracksToAdd { get; init; }

    /// <summary>The identifiers of the tracks to remove from the cache.</summary>
    [JsonPropertyName("tracksToDelete")]
    public IReadOnlyList<string>? TracksToDelete { get; init; }

    /// <summary>The time windows when downloading is preferred.</summary>
    [JsonPropertyName("downloadIntervals")]
    public IReadOnlyList<RotorCacheInterval>? DownloadIntervals { get; init; }

    /// <summary>When the next recommendation request should be made, as a Unix timestamp.</summary>
    [JsonPropertyName("nextRequestTime")]
    public long? NextRequestTime { get; init; }

    /// <summary>Opaque program data to send back with the next cache recommendation request.</summary>
    [JsonPropertyName("programData")]
    public IReadOnlyList<int>? ProgramData { get; init; }
}

/// <summary>A time window when the client may download cached tracks.</summary>
public sealed class RotorCacheInterval
{
    /// <summary>The start of the window as reported by the API.</summary>
    public string? Start { get; init; }

    /// <summary>The end of the window as reported by the API.</summary>
    public string? End { get; init; }

    /// <summary>The time zone the window is expressed in.</summary>
    [JsonPropertyName("timeZone")]
    public string? TimeZone { get; init; }
}

/// <summary>The opaque payload the server returns to seed offline recommendations.</summary>
public sealed class RotorOfflineRecommender
{
    /// <summary>Integer values describing the recommended offline queue.</summary>
    [JsonPropertyName("offlineRecommenderSource")]
    public IReadOnlyList<int>? OfflineRecommenderSource { get; init; }
}

/// <summary>A track already stored on the device, sent to the smart cache recommender.</summary>
public sealed class RotorCachedTrack
{
    /// <summary>The track identifier.</summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>When the track was cached, as Unix time in seconds.</summary>
    public long Timestamp { get; init; }
}
