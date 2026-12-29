using System.Text.Json.Serialization;
using YandexMusic.Models.Albums;
using YandexMusic.Models.Artists;
using YandexMusic.Models.Catalogue;
using YandexMusic.Models.Playlists;
using YandexMusic.Models.Tracks;
using YandexMusic.Models.WaveRooms;
using YandexMusic.Serialization;

namespace YandexMusic.Models.Landing;

/// <summary>A paginated list of landing items, such as a liked collection block.</summary>
public sealed class LandingItems
{
    /// <summary>The list title, when present.</summary>
    public string? Title { get; init; }

    /// <summary>The items on the page, in display order.</summary>
    public IReadOnlyList<LandingItem>? Items { get; init; }

    /// <summary>Pagination information, when present.</summary>
    public Pager? Pager { get; init; }

    /// <summary>The web presentation metadata of the list, when present.</summary>
    public LandingItemsWeb? Web { get; init; }
}

/// <summary>A single item of a <see cref="LandingItems"/> list.</summary>
public sealed class LandingItem
{
    /// <summary>The item type used to interpret <see cref="Data"/>.</summary>
    public string? Type { get; init; }

    /// <summary>The item payload, when present.</summary>
    public LandingItemData? Data { get; init; }

    /// <summary>The item title, when present.</summary>
    public string? Title { get; init; }

    /// <summary>The radio station identifier, when the item is a station.</summary>
    public string? StationId { get; init; }

    /// <summary>The item image URL, when present.</summary>
    public string? ImageUrl { get; init; }

    /// <summary>The visual style of the item, when present.</summary>
    public LandingItemStyle? Style { get; init; }

    /// <summary>The time the item was liked, when present.</summary>
    public string? LikeTimestamp { get; init; }
}

/// <summary>
/// The payload of a <see cref="LandingItem"/>. The populated fields depend on the item type; it can
/// describe an album, artist, playlist, track, chart entry, clip, wave or a rich-text entry.
/// </summary>
public sealed class LandingItemData
{
    /// <summary>The item or collection identifier, when present.</summary>
    public string? Id { get; init; }

    /// <summary>The title, when present.</summary>
    public string? Title { get; init; }

    /// <summary>The description of a personal playlist, when present.</summary>
    public string? Description { get; init; }

    /// <summary>The type of a personal playlist, when present.</summary>
    public string? PlaylistType { get; init; }

    /// <summary>The album, when present.</summary>
    public Album? Album { get; init; }

    /// <summary>The album artists, when present.</summary>
    public IReadOnlyList<Artist>? Artists { get; init; }

    /// <summary>The artist, when present.</summary>
    public Artist? Artist { get; init; }

    /// <summary>The playlist, when present.</summary>
    public Playlist? Playlist { get; init; }

    /// <summary>The track, when present.</summary>
    public Track? Track { get; init; }

    /// <summary>The chart position, when present.</summary>
    public ChartPosition? Chart { get; init; }

    /// <summary>The number of likes, when present.</summary>
    public int? LikesCount { get; init; }

    /// <summary>The number of tracks, when present.</summary>
    public int? TrackCount { get; init; }

    /// <summary>Whether the Bookmate option is required, when reported.</summary>
    public bool? BookmateOptionRequired { get; init; }

    /// <summary>The availability of the trailer, when present.</summary>
    public AlbumTrailerStatus? Trailer { get; init; }

    /// <summary>The action triggered when the item is tapped, when present.</summary>
    public SkeletonViewAllAction? Action { get; init; }

    /// <summary>The collection covers, when present. Bare cover URIs become covers with only a URI.</summary>
    [JsonConverter(typeof(CoverListConverter))]
    public IReadOnlyList<Cover>? Covers { get; init; }

    /// <summary>The clip, when present.</summary>
    public Clip? Clip { get; init; }

    /// <summary>The wave, when present.</summary>
    public Wave? Wave { get; init; }

    /// <summary>The wave agent, when present.</summary>
    public WaveAgent? Agent { get; init; }

    /// <summary>The room for listening to the wave together, when present.</summary>
    public WaveRoom? Room { get; init; }

    /// <summary>The item cover, when present.</summary>
    public Cover? Cover { get; init; }

    /// <summary>The visual style of the item, when present.</summary>
    public LandingItemStyle? Style { get; init; }

    /// <summary>The personal playlist identifier used for the "from" parameter, when present.</summary>
    public string? IdForFrom { get; init; }

    /// <summary>Whether the personal playlist has an update, when reported.</summary>
    public bool? Notify { get; init; }

    /// <summary>The type of the generated playlist, when present.</summary>
    public string? GeneratedPlaylistType { get; init; }

    /// <summary>The release date, when present.</summary>
    public string? ReleaseDate { get; init; }

    /// <summary>The date the upcoming release was pre-saved, when present.</summary>
    public string? PresaveDate { get; init; }

    /// <summary>The time left until the release, in milliseconds, when present.</summary>
    public long? MillisecondsUntilRelease { get; init; }

    /// <summary>The action that opens the full list of the item, when present.</summary>
    public SkeletonViewAllAction? ViewAllAction { get; init; }
}

/// <summary>The visual style overrides of a <see cref="LandingItem"/>.</summary>
public sealed class LandingItemStyle
{
    /// <summary>The image layout type, when present.</summary>
    public string? ImagesLayoutType { get; init; }

    /// <summary>The background color in HEX, when present.</summary>
    public string? BackgroundColor { get; init; }

    /// <summary>The title color in HEX, when present.</summary>
    public string? TitleColor { get; init; }
}

/// <summary>The web presentation metadata of a <see cref="LandingItems"/> list.</summary>
public sealed class LandingItemsWeb
{
    /// <summary>The page metadata for link previews, when present.</summary>
    public LandingItemsWebMeta? Meta { get; init; }
}

/// <summary>The link-preview metadata of a landing items page.</summary>
public sealed class LandingItemsWebMeta
{
    /// <summary>The page title, when present.</summary>
    public string? Title { get; init; }

    /// <summary>The page description, when present.</summary>
    public string? Description { get; init; }
}
