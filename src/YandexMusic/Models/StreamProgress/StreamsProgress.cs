using System.Text.Json.Serialization;
using YandexMusic.Serialization;

namespace YandexMusic.Models.StreamProgress;

/// <summary>The changed listening positions of podcast episodes and audiobook chapters.</summary>
public sealed class StreamsProgress
{
    /// <summary>The synchronization timestamp to pass to the next sync request, when present.</summary>
    public string? LastSyncTimestamp { get; init; }

    /// <summary>The listening positions.</summary>
    public IReadOnlyList<TrackStream>? TrackStreams { get; init; }
}

/// <summary>The saved listening position of one podcast episode or audiobook chapter.</summary>
public sealed class TrackStream
{
    /// <summary>The track identifier.</summary>
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? TrackId { get; init; }

    /// <summary>The listening position in seconds.</summary>
    public double? PositionSec { get; init; }

    /// <summary>The total track length in seconds.</summary>
    public double? TrackLengthSec { get; init; }

    /// <summary>Whether the track has been listened to the end.</summary>
    public bool? Finished { get; init; }

    /// <summary>The time of the position change in ISO 8601 form.</summary>
    public string? Timestamp { get; init; }
}
