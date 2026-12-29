using System.Text.Json.Serialization;
using YandexMusic.Models.Albums;
using YandexMusic.Models.Artists;
using YandexMusic.Serialization;

namespace YandexMusic.Models.Tracks;

/// <summary>
/// File information for several tracks: only the list matching the endpoint that was called is
/// populated (<see cref="DownloadInfos"/> for the v1 batch and <see cref="FileInfos"/> for v2).
/// </summary>
public sealed class FileInfoBatch
{
    /// <summary>The renditions returned by the <c>get-file-info/batch</c> endpoint, when called.</summary>
    public IReadOnlyList<TrackFileDownloadInfo>? DownloadInfos { get; init; }

    /// <summary>The renditions returned by the v2 batch endpoint, when called.</summary>
    public IReadOnlyList<TrackFileDownloadInfo>? FileInfos { get; init; }
}

/// <summary>A track in the shortened v2 representation.</summary>
public sealed class TrackV2
{
    /// <summary>The track identifier.</summary>
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string Id { get; init; } = string.Empty;

    /// <summary>The canonical track identifier, when different from <see cref="Id"/>.</summary>
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? RealId { get; init; }

    /// <summary>The track title.</summary>
    public string? Title { get; init; }

    /// <summary>The track version qualifier, when present.</summary>
    public string? VersionTitle { get; init; }

    /// <summary>The track type, when present.</summary>
    public string? Type { get; init; }

    /// <summary>Whether the track can be played, when reported.</summary>
    public bool? Playable { get; init; }

    /// <summary>The track duration in milliseconds, when present.</summary>
    public long? DurationMs { get; init; }

    /// <summary>The album the track belongs to, when present.</summary>
    public Album? Album { get; init; }

    /// <summary>The artists credited on the track, when present.</summary>
    public IReadOnlyList<Artist>? Artists { get; init; }

    /// <summary>The track cover, when present.</summary>
    public Cover? Cover { get; init; }

    /// <summary>The cutout artist cover, when present.</summary>
    public Cover? ArtistCutoutCover { get; init; }

    /// <summary>The fade envelope of the track, when present.</summary>
    public Fade? Fade { get; init; }

    /// <summary>The lyrics availability label, when present.</summary>
    public string? LyricsAvailability { get; init; }

    /// <summary>The options the track is available for, when present.</summary>
    public IReadOnlyList<string>? AvailableForOptions { get; init; }

    /// <summary>The disclaimer codes attached to the track, when present.</summary>
    public IReadOnlyList<string>? Disclaimers { get; init; }

    /// <summary>Whether the track is content for children, when reported.</summary>
    public bool? ChildContent { get; init; }

    /// <summary>Whether the player should remember the playback position, when reported.</summary>
    public bool? RememberPosition { get; init; }

    /// <summary>Whether a trailer is available, when reported.</summary>
    public bool? HasTrailer { get; init; }

    /// <summary>The track source, when present.</summary>
    public string? TrackSource { get; init; }

    /// <summary>The publication date, when present.</summary>
    public string? PubDate { get; init; }

    /// <summary>The identifier of the background video, when present.</summary>
    public string? BackgroundVideoId { get; init; }

    /// <summary>The artist name of a user-uploaded track, when present.</summary>
    public string? UgcArtistName { get; init; }
}

/// <summary>The v2 batch response: the tracks that were found and the errors for those that were not.</summary>
public sealed class TracksV2
{
    /// <summary>The found tracks.</summary>
    public IReadOnlyList<TrackV2>? Tracks { get; init; }

    /// <summary>The tracks that could not be resolved.</summary>
    public IReadOnlyList<TrackV2Error>? Errors { get; init; }
}

/// <summary>Describes why a requested track was not found by the v2 batch endpoint.</summary>
public sealed class TrackV2Error
{
    /// <summary>The requested track identifier.</summary>
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Id { get; init; }

    /// <summary>The error code or message.</summary>
    public string? Error { get; init; }
}

/// <summary>The availability of a set of tracks, as returned by the availability endpoints.</summary>
public sealed class TracksAvailability
{
    /// <summary>The availability of each requested track.</summary>
    public IReadOnlyList<TrackAvailability>? Availabilities { get; init; }
}

/// <summary>The known or reported availability of one track.</summary>
public sealed class TrackAvailability
{
    /// <summary>The track identifier.</summary>
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? TrackId { get; init; }

    /// <summary>Whether the track is available, when known.</summary>
    public bool? Available { get; init; }
}

/// <summary>A lyrics view event sent to the <c>lyric-views</c> endpoint. Unset fields are omitted from the request.</summary>
public sealed class LyricView
{
    /// <summary>The unique view identifier in UUID form.</summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>The track whose lyrics were viewed.</summary>
    public string TrackId { get; init; } = string.Empty;

    /// <summary>The lyrics identifier from <see cref="TrackLyrics"/>.</summary>
    public long? LyricId { get; init; }

    /// <summary>The lyrics identifier at the lyrics provider, when present.</summary>
    public string? ExternalLyricId { get; init; }

    /// <summary>The lyrics provider identifier, when present.</summary>
    public long? MajorId { get; init; }

    /// <summary>The lyrics format. Known values: <c>TEXT</c>, <c>LRC</c>, <c>RICH_JSON</c>.</summary>
    public string? LyricFormat { get; init; }

    /// <summary>The album the track was played from, when present.</summary>
    public string? AlbumId { get; init; }

    /// <summary>The playlist the track was played from in <c>uid:kind</c> form, when present.</summary>
    public string? PlaylistId { get; init; }

    /// <summary>The number of clicks on the lyrics provider label.</summary>
    public int? MajorLabelClicks { get; init; }
}

/// <summary>The result of submitting lyrics views.</summary>
public sealed class LyricViewsStatus
{
    /// <summary>The processing status reported by the API, when present.</summary>
    public string? Status { get; init; }
}
