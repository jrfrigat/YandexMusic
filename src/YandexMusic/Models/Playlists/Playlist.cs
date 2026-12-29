using System.Text.Json;
using System.Text.Json.Serialization;
using YandexMusic.Models.Artists;
using YandexMusic.Models.Tracks;
using YandexMusic.Serialization;

namespace YandexMusic.Models.Playlists;

/// <summary>Who can see a playlist.</summary>
[JsonConverter(typeof(TolerantEnumConverter<PlaylistVisibility>))]
public enum PlaylistVisibility
{
    /// <summary>An unrecognised visibility.</summary>
    Unknown = 0,

    /// <summary>Visible to everyone.</summary>
    Public,

    /// <summary>Visible only to the owner.</summary>
    Private,
}

/// <summary>A genre or mood tag attached to a playlist.</summary>
public sealed class PlaylistTag
{
    /// <summary>The tag identifier.</summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>The human-readable tag value.</summary>
    public string Value { get; init; } = string.Empty;
}

/// <summary>A playlist of tracks.</summary>
public sealed class Playlist
{
    /// <summary>The playlist owner. Artist playlists (in the artist brief info) come without one.</summary>
    public User? Owner { get; init; }

    /// <summary>The globally-unique playlist identifier.</summary>
    public string? PlaylistUuid { get; init; }

    /// <summary>The owner's user identifier.</summary>
    public long Uid { get; init; }

    /// <summary>The playlist kind, unique per owner. Together with <see cref="Uid"/> it identifies the playlist.</summary>
    public long Kind { get; init; }

    /// <summary>The playlist title.</summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>The plain-text description, when present.</summary>
    public string? Description { get; init; }

    /// <summary>The formatted (HTML) description, when present.</summary>
    public string? DescriptionFormatted { get; init; }

    /// <summary>The current revision number, incremented on every change.</summary>
    public int Revision { get; init; }

    /// <summary>The snapshot number used for optimistic concurrency when modifying the playlist.</summary>
    public int Snapshot { get; init; }

    /// <summary>The number of tracks in the playlist.</summary>
    public int TrackCount { get; init; }

    /// <summary>Who can see the playlist.</summary>
    public PlaylistVisibility Visibility { get; init; }

    /// <summary>Whether the playlist can be edited collaboratively.</summary>
    public bool Collective { get; init; }

    /// <summary>Whether the playlist is available in the current region.</summary>
    public bool Available { get; init; }

    /// <summary>When the playlist was created, when known.</summary>
    public DateTimeOffset? Created { get; init; }

    /// <summary>When the playlist was last modified, when known.</summary>
    public DateTimeOffset? Modified { get; init; }

    /// <summary>The total duration of the playlist, in milliseconds.</summary>
    public long DurationMs { get; init; }

    /// <summary>The number of users who liked the playlist.</summary>
    public int LikesCount { get; init; }

    /// <summary>The structured cover image, when available.</summary>
    public Cover? Cover { get; init; }

    /// <summary>The Open Graph image URI template, when available.</summary>
    public string? OgImage { get; init; }

    /// <summary>The tracks, each wrapped with its playlist metadata. Empty when not requested.</summary>
    public IReadOnlyList<TrackShort> Tracks { get; init; } = [];

    /// <summary>Pagination information, when the tracks were paged.</summary>
    public Pager? Pager { get; init; }

    /// <summary>The genre/mood tags attached to the playlist, when available.</summary>
    public IReadOnlyList<PlaylistTag>? Tags { get; init; }

    /// <summary>The kind of auto-generated playlist (for example the "playlist of the day"), when applicable.</summary>
    public string? GeneratedPlaylistType { get; init; }

    /// <summary>The analytics context identifier the playlist was opened from, when provided.</summary>
    public string? IdForFrom { get; init; }

    /// <summary>The call-to-action button of the playlist page, when present.</summary>
    public ActionButton? ActionButton { get; init; }

    /// <summary>The kind of artist playlist. Known values: <c>TOP</c>, <c>SIMILAR</c>.</summary>
    public string? ArtistPlaylistType { get; init; }

    /// <summary>Whether the playlist is content for children.</summary>
    public bool? ChildContent { get; init; }

    /// <summary>The accent colors derived from the cover.</summary>
    public DerivedColors? DerivedColors { get; init; }

    /// <summary>Marks a personal playlist and how to address its listener.</summary>
    public MadeForUser? MadeForUser { get; init; }

    /// <summary>"My wave" seeded from the playlist, when the page promotes one.</summary>
    public CustomWave? CustomWave { get; init; }

    /// <summary>Marks a playlist generated for a specific listener, when present.</summary>
    public MadeFor? MadeFor { get; init; }

    /// <summary>Playback statistics shown on the playlist page, when present.</summary>
    public PlayCounter? PlayCounter { get; init; }

    /// <summary>Explains why the playlist is absent, when reported.</summary>
    public PlaylistAbsence? PlaylistAbsence { get; init; }

    /// <summary>The URL part identifying the playlist page, when present.</summary>
    public string? UrlPart { get; init; }

    /// <summary>Whether the playlist is shown as a banner, when reported.</summary>
    public bool? IsBanner { get; init; }

    /// <summary>Whether the playlist is a premiere, when reported.</summary>
    public bool? IsPremiere { get; init; }

    /// <summary>The Open Graph title of the playlist page, when present.</summary>
    public string? OgTitle { get; init; }

    /// <summary>The Open Graph description of the playlist page, when present.</summary>
    public string? OgDescription { get; init; }

    /// <summary>The playlist image URL, when present.</summary>
    public string? Image { get; init; }

    /// <summary>The cover without text overlay, when present.</summary>
    public Cover? CoverWithoutText { get; init; }

    /// <summary>A contest attached to the playlist, when present.</summary>
    public Contest? Contest { get; init; }

    /// <summary>The page background color, when present.</summary>
    public string? BackgroundColor { get; init; }

    /// <summary>The page text color, when present.</summary>
    public string? TextColor { get; init; }

    /// <summary>A placeholder description shown before the playlist is populated, when present.</summary>
    public string? DummyDescription { get; init; }

    /// <summary>A placeholder page description, when present.</summary>
    public string? DummyPageDescription { get; init; }

    /// <summary>The placeholder cover image, when present.</summary>
    public Cover? DummyCover { get; init; }

    /// <summary>The placeholder rollover cover image, when present.</summary>
    public Cover? DummyRolloverCover { get; init; }

    /// <summary>Structured Open Graph metadata of the playlist, when present.</summary>
    public OpenGraphData? OgData { get; init; }

    /// <summary>Branding styling of the playlist page, when present.</summary>
    public Brand? Branding { get; init; }

    /// <summary>The Metrika counter identifier, when present.</summary>
    public long? MetrikaId { get; init; }

    /// <summary>The identifiers of the playlist's co-authors.</summary>
    public IReadOnlyList<long> Coauthors { get; init; } = [];

    /// <summary>The artist the playlist is dedicated to, when present.</summary>
    public IReadOnlyList<Artist> TopArtist { get; init; } = [];

    /// <summary>Recently played track references of the playlist, when present.</summary>
    public IReadOnlyList<TrackId> RecentTracks { get; init; } = [];

    /// <summary>Pre-roll payloads attached to the playlist, when present.</summary>
    public IReadOnlyList<JsonElement>? Prerolls { get; init; }

    /// <summary>Playlists similar to this one, when present.</summary>
    public IReadOnlyList<Playlist> SimilarPlaylists { get; init; } = [];

    /// <summary>Other playlists of the owner, when present.</summary>
    public IReadOnlyList<Playlist> LastOwnerPlaylists { get; init; } = [];

    /// <summary>The animated cover URI template, when present.</summary>
    public string? AnimatedCoverUri { get; init; }

    /// <summary>Whether the listener has played the playlist before, when reported.</summary>
    public bool? EverPlayed { get; init; }

    /// <summary>The playlist content type (for example <c>playlist</c>), when present.</summary>
    public string? Type { get; init; }

    /// <summary>Whether the playlist is ready to play, when reported.</summary>
    public bool? Ready { get; init; }

    /// <summary>Attribution payload of the playlist, when present.</summary>
    public JsonElement? IsForFrom { get; init; }

    /// <summary>The region restrictions payload of the playlist, when present.</summary>
    public JsonElement? Regions { get; init; }

    /// <summary>Whether the playlist has a trailer, when reported.</summary>
    public bool? HasTrailer { get; init; }

    /// <summary>Availability of the playlist trailer, when present.</summary>
    public PlaylistAvailability? Trailer { get; init; }

    /// <summary>The URL of the background video of the playlist page, when present.</summary>
    public string? BackgroundVideoUrl { get; init; }

    /// <summary>The identifier of the background video of the playlist page, when present.</summary>
    public string? BackgroundVideoId { get; init; }

    /// <summary>The background image URL of the playlist page, when present.</summary>
    public string? BackgroundImageUrl { get; init; }

    /// <summary>The personal accent color of the playlist, when reported.</summary>
    public int? PersonalColor { get; init; }

    /// <summary>Listener-specific playback data of the playlist, when present.</summary>
    public PlaylistPersonalData? PersonalData { get; init; }

    /// <summary>The remaining playback duration of the playlist, when reported.</summary>
    public long? DurationLeft { get; init; }

    /// <summary>The identifier of the landing block entity this playlist belongs to, when present.</summary>
    public string? BlockEntityDataId { get; init; }
}
