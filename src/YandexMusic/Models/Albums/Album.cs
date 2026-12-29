using System.Text.Json;
using System.Text.Json.Serialization;
using YandexMusic.Models.Artists;
using YandexMusic.Models.Tracks;
using YandexMusic.Serialization;

namespace YandexMusic.Models.Albums;

/// <summary>The kind of content an <see cref="Album"/> holds.</summary>
[JsonConverter(typeof(TolerantEnumConverter<AlbumMetaType>))]
public enum AlbumMetaType
{
    /// <summary>An unrecognised album type.</summary>
    Unknown = 0,

    /// <summary>A music album.</summary>
    Music,

    /// <summary>A podcast.</summary>
    Podcast,

    /// <summary>An audiobook.</summary>
    AudioBook,
}

/// <summary>The position of a track within an album (disc volume and one-based index).</summary>
public sealed class TrackPosition
{
    /// <summary>The disc/volume number, starting at 1.</summary>
    public int Volume { get; init; }

    /// <summary>The track index within the volume, starting at 1.</summary>
    public int Index { get; init; }
}

/// <summary>
/// An album. This is the shape returned inline inside tracks; the album endpoints return the same
/// type with additional fields populated.
/// </summary>
public sealed class Album
{
    /// <summary>The album identifier. The API may send it as a number or a string, so it is normalized to a string.</summary>
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string Id { get; init; } = string.Empty;

    /// <summary>The album title.</summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>The kind of content the album holds.</summary>
    public AlbumMetaType MetaType { get; init; }

    /// <summary>The album classification (for example <c>single</c> or <c>compilation</c>), when present.</summary>
    public string? Type { get; init; }

    /// <summary>A content warning such as <c>explicit</c>, when present.</summary>
    public string? ContentWarning { get; init; }

    /// <summary>The release year, when known.</summary>
    public int? Year { get; init; }

    /// <summary>The full release date, when known.</summary>
    public DateTimeOffset? ReleaseDate { get; init; }

    /// <summary>The cover URI template (with a <c>%%</c> size placeholder), when available.</summary>
    public string? CoverUri { get; init; }

    /// <summary>The structured cover image, when available.</summary>
    public Cover? Cover { get; init; }

    /// <summary>The Open Graph image URI template, when available.</summary>
    public string? OgImage { get; init; }

    /// <summary>The accent colours derived from the cover art, when available.</summary>
    public DerivedColors? DerivedColors { get; init; }

    /// <summary>The primary genre identifier, when known.</summary>
    public string? Genre { get; init; }

    /// <summary>The meta-tag identifier the album belongs to, when known.</summary>
    public string? MetaTagId { get; init; }

    /// <summary>The record labels the album was released under.</summary>
    [JsonConverter(typeof(LabelListConverter))]
    public IReadOnlyList<Label>? Labels { get; init; }

    /// <summary>Whether the album has a trailer.</summary>
    public bool HasTrailer { get; init; }

    /// <summary>The number of tracks in the album.</summary>
    public int TrackCount { get; init; }

    /// <summary>The number of users who liked the album.</summary>
    public int LikesCount { get; init; }

    /// <summary>The artists credited on the album.</summary>
    public IReadOnlyList<Artist> Artists { get; init; } = [];

    /// <summary>Whether the album is available in the current region.</summary>
    public bool Available { get; init; }

    /// <summary>Whether the album is available to Yandex Plus subscribers.</summary>
    public bool AvailableForPremiumUsers { get; init; }

    /// <summary>Whether the album is available on mobile.</summary>
    public bool AvailableForMobile { get; init; }

    /// <summary>Whether only part of the album is available.</summary>
    public bool AvailablePartially { get; init; }

    /// <summary>The identifiers of the album's "best" tracks, when provided.</summary>
    public IReadOnlyList<long>? Bests { get; init; }

    /// <summary>The position of the containing track within this album, when present.</summary>
    public TrackPosition? TrackPosition { get; init; }

    /// <summary>
    /// The album's tracks, grouped by disc/volume. Only populated by the "with tracks" endpoint;
    /// <see langword="null"/> otherwise.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<Track>>? Volumes { get; init; }

    /// <summary>The order tracks are sorted in, when provided by the "with tracks" endpoint.</summary>
    public string? SortOrder { get; init; }

    /// <summary>Pagination information, when provided by the "with tracks" endpoint.</summary>
    public Pager? Pager { get; init; }

    /// <summary>The background image URL of the album page.</summary>
    public string? BackgroundImageUrl { get; init; }

    /// <summary>"My wave" seeded from the album, when the page promotes one.</summary>
    public CustomWave? CustomWave { get; init; }

    /// <summary>The total duration of the album, in seconds.</summary>
    public long? DurationSec { get; init; }

    /// <summary>Whether a trailer is available for the album.</summary>
    public AlbumTrailerStatus? Trailer { get; init; }

    /// <summary>Whether the album is content for children.</summary>
    public bool? ChildContent { get; init; }

    /// <summary>The call-to-action button of the album page, when present.</summary>
    public ActionButton? ActionButton { get; init; }

    /// <summary>An error message the API attached to the album, when present.</summary>
    public string? Error { get; init; }

    /// <summary>The album version qualifier, when present.</summary>
    public string? Version { get; init; }

    /// <summary>The year the album was originally released, when known.</summary>
    public int? OriginalReleaseYear { get; init; }

    /// <summary>The accent text color of the album page, when present.</summary>
    public string? TextColor { get; init; }

    /// <summary>A short plain-text description of the album, when present.</summary>
    public string? ShortDescription { get; init; }

    /// <summary>The full plain-text description of the album, when present.</summary>
    public string? Description { get; init; }

    /// <summary>Whether the album is marked as a premiere, when reported.</summary>
    public bool? IsPremiere { get; init; }

    /// <summary>Whether the album is presented as a banner, when reported.</summary>
    public bool? IsBanner { get; init; }

    /// <summary>The internal storage directory of the album, when present.</summary>
    public string? StorageDir { get; init; }

    /// <summary>Purchase offer payloads attached to the album, when present.</summary>
    public IReadOnlyList<JsonElement>? Buy { get; init; }

    /// <summary>Whether the album is marked as recently released, when reported.</summary>
    public bool? Recent { get; init; }

    /// <summary>Whether the album is marked as very important, when reported.</summary>
    public bool? VeryImportant { get; init; }

    /// <summary>Other album entries that duplicate this one in the catalogue, when provided.</summary>
    public IReadOnlyList<Album> Duplicates { get; init; } = [];

    /// <summary>Pre-roll payloads attached to the album, when present.</summary>
    public IReadOnlyList<JsonElement>? Prerolls { get; init; }

    /// <summary>The regions the album is available in, when reported.</summary>
    public IReadOnlyList<string>? Regions { get; init; }

    /// <summary>Whether the album is available as a ringback tone, when reported.</summary>
    public bool? AvailableAsRbt { get; init; }

    /// <summary>Whether lyrics are available for the album, when reported.</summary>
    public bool? LyricsAvailable { get; init; }

    /// <summary>Whether the player should remember the playback position in the album, when reported.</summary>
    public bool? RememberPosition { get; init; }

    /// <summary>The nested albums of a composite album, when present.</summary>
    public IReadOnlyList<Album>? Albums { get; init; }

    /// <summary>The total duration of the album, in milliseconds, when reported.</summary>
    public long? DurationMs { get; init; }

    /// <summary>Whether the album has explicit content, when reported.</summary>
    public bool? Explicit { get; init; }

    /// <summary>When the album becomes available, when scheduled.</summary>
    public string? StartDate { get; init; }

    /// <summary>The replacement album information for a deprecated album, when present.</summary>
    public Deprecation? Deprecation { get; init; }

    /// <summary>The regions the album is available in, as region codes, when reported.</summary>
    public IReadOnlyList<string>? AvailableRegions { get; init; }

    /// <summary>The option packages the album is available under, when reported.</summary>
    public IReadOnlyList<string>? AvailableForOptions { get; init; }

    /// <summary>Whether the listener has finished listening to the album, when reported.</summary>
    public bool? ListeningFinished { get; init; }

    /// <summary>The disclaimer codes attached to the album, when any.</summary>
    public IReadOnlyList<string>? Disclaimers { get; init; }

    /// <summary>The identifier of the background video of the album page, when present.</summary>
    public string? BackgroundVideoId { get; init; }

    /// <summary>The URL of the background video of the album page, when present.</summary>
    public string? BackgroundVideoUrl { get; init; }

    /// <summary>The album type reported separately from <see cref="MetaType"/>, when present.</summary>
    public string? AlbumType { get; init; }

    /// <summary>The content restrictions attached to the album, when present.</summary>
    public ContentRestrictions? ContentRestrictions { get; init; }

    /// <summary>The remaining playback duration of the album, when reported.</summary>
    public long? DurationLeft { get; init; }

    /// <summary>The identifier of the landing block entity this album belongs to, when present.</summary>
    public string? BlockEntityDataId { get; init; }
}
