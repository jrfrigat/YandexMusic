using System.Text.Json.Serialization;
using YandexMusic.Models.Landing;
using YandexMusic.Serialization;

namespace YandexMusic.Models.Tracks;

/// <summary>
/// A track as it appears inside a playlist or library: a lightweight reference that carries the
/// playlist-specific metadata and, when the endpoint includes it, the full <see cref="Track"/>.
/// </summary>
public sealed class TrackShort
{
    /// <summary>
    /// The track identifier. The API may send this as a number or a string, so it is normalized to a
    /// string to match <see cref="Tracks.Track.Id"/>.
    /// </summary>
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string Id { get; init; } = string.Empty;

    /// <summary>The album identifier the track is referenced from, when provided.</summary>
    public string? AlbumId { get; init; }

    /// <summary>The original position of the track within its container.</summary>
    public int OriginalIndex { get; init; }

    /// <summary>The position of the track in the container's shuffled order, when the container was shuffled.</summary>
    public int? OriginalShuffleIndex { get; init; }

    /// <summary>When the track was added to the container, when known.</summary>
    public DateTimeOffset? Timestamp { get; init; }

    /// <summary>The full track, when the endpoint embeds it; otherwise <see langword="null"/>.</summary>
    public Track? Track { get; init; }

    /// <summary>How many times the track was played in this container, when reported.</summary>
    public int? PlayCount { get; init; }

    /// <summary>Whether the track was recently added to the container, when reported.</summary>
    public bool? Recent { get; init; }

    /// <summary>The chart position of the track, when it is charted.</summary>
    public Chart? Chart { get; init; }

    /// <summary>The content restrictions attached to the track, when present.</summary>
    public ContentRestrictions? ContentRestrictions { get; init; }
}
