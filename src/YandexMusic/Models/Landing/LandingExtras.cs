using System.Text.Json;
using YandexMusic.Models.Albums;
using YandexMusic.Models.Artists;
using YandexMusic.Models.Metatags;
using YandexMusic.Models.Playlists;
using YandexMusic.Models.Tracks;

namespace YandexMusic.Models.Landing;

/// <summary>A batch of the infinite landing feed: its number and the rows of entities.</summary>
public sealed class InfiniteFeed
{
    /// <summary>The batch number, when present.</summary>
    public int? BatchNumber { get; init; }

    /// <summary>Whether another batch is available, when reported.</summary>
    public bool? HasNextBatch { get; init; }

    /// <summary>The rows of the batch, when present.</summary>
    public IReadOnlyList<InfiniteFeedRow>? Rows { get; init; }

    /// <summary>Whether the seasonal "pumpkin" presentation is active, when present.</summary>
    public bool? Pumpkin { get; init; }
}

/// <summary>A horizontal row of entities in an <see cref="InfiniteFeed"/>.</summary>
public sealed class InfiniteFeedRow
{
    /// <summary>The row identifier, when present.</summary>
    public string? RowId { get; init; }

    /// <summary>The row type, when present.</summary>
    public string? Type { get; init; }

    /// <summary>The type used when building "from" attribution strings, when present.</summary>
    public string? TypeForFrom { get; init; }

    /// <summary>The row title, when present.</summary>
    public string? Title { get; init; }

    /// <summary>The entities of the row, when present.</summary>
    public IReadOnlyList<InfiniteFeedEntity>? Entities { get; init; }
}

/// <summary>A single entity in an <see cref="InfiniteFeedRow"/>.</summary>
public sealed class InfiniteFeedEntity
{
    /// <summary>The entity type, when present.</summary>
    public string? Type { get; init; }

    /// <summary>The auto-playlist type of the entity, when present.</summary>
    public string? AutoPlaylistType { get; init; }

    /// <summary>The playlist behind the entity, when present.</summary>
    public Playlist? Data { get; init; }
}

/// <summary>The special themed header of the landing page, when the API offers one.</summary>
public sealed class SpecialHeader
{
    /// <summary>The header title, when present.</summary>
    public string? Title { get; init; }

    /// <summary>The styling for the light theme, when present.</summary>
    public SpecialHeaderTheme? LightTheme { get; init; }

    /// <summary>The styling for the dark theme, when present.</summary>
    public SpecialHeaderTheme? DarkTheme { get; init; }

    /// <summary>The header button, when present.</summary>
    public SpecialHeaderButton? Button { get; init; }

    /// <summary>The decorative doodle, when present.</summary>
    public SpecialHeaderDoodle? Doodle { get; init; }
}

/// <summary>The colors and images of a <see cref="SpecialHeader"/> theme.</summary>
public sealed class SpecialHeaderTheme
{
    /// <summary>The background image URL, when present.</summary>
    public string? BgImageUrl { get; init; }

    /// <summary>The animated background URL, when present.</summary>
    public string? AnimationUrl { get; init; }

    /// <summary>The button background color, when present.</summary>
    public string? ButtonColor { get; init; }

    /// <summary>The button text color, when present.</summary>
    public string? ButtonTitleColor { get; init; }

    /// <summary>The body text color, when present.</summary>
    public string? TextColor { get; init; }

    /// <summary>The title text color, when present.</summary>
    public string? TitleColor { get; init; }

    /// <summary>The doodle image URL, when present.</summary>
    public string? DoodleImageUrl { get; init; }
}

/// <summary>The call-to-action button of a <see cref="SpecialHeader"/>.</summary>
public sealed class SpecialHeaderButton
{
    /// <summary>The button label, when present.</summary>
    public string? Title { get; init; }

    /// <summary>The action the button triggers, when present.</summary>
    public SkeletonViewAllAction? Action { get; init; }
}

/// <summary>The decorative drawing of a <see cref="SpecialHeader"/>.</summary>
public sealed class SpecialHeaderDoodle
{
    /// <summary>The action the doodle triggers, when present.</summary>
    public SkeletonViewAllAction? Action { get; init; }
}

/// <summary>The popular items of one genre for a period (albums, artists or tracks).</summary>
public sealed class TopByGenre
{
    /// <summary>The genre identifier, when present.</summary>
    public string? Genre { get; init; }

    /// <summary>Pagination information, when present.</summary>
    public Pager? Pager { get; init; }

    /// <summary>The popular albums of the genre, when requested.</summary>
    public IReadOnlyList<Album>? Albums { get; init; }

    /// <summary>The popular artists of the genre, each with popular tracks, when requested.</summary>
    public IReadOnlyList<MetatagArtistEntry>? Artists { get; init; }

    /// <summary>The popular tracks of the genre, when requested.</summary>
    public IReadOnlyList<Track>? Tracks { get; init; }
}

/// <summary>The preview payload of a landing promotion, wrapping a <see cref="Promotion"/>.</summary>
public sealed class PromotionPreview
{
    /// <summary>The promotion data, when present.</summary>
    public Promotion? Data { get; init; }
}

/// <summary>A promotion from the personalized feed with its content and link metadata.</summary>
public sealed class FeedPromotion
{
    /// <summary>The promotion identifier, when present.</summary>
    public string? PromoId { get; init; }

    /// <summary>The promotion title, when present.</summary>
    public string? Title { get; init; }

    /// <summary>The promotion subtitle, when present.</summary>
    public string? Subtitle { get; init; }

    /// <summary>The heading above the title, when present.</summary>
    public string? Heading { get; init; }

    /// <summary>The promotion category, when present.</summary>
    public string? Category { get; init; }

    /// <summary>The URL the title links to, when present.</summary>
    public string? TitleUrl { get; init; }

    /// <summary>The URL the subtitle links to, when present.</summary>
    public string? SubtitleUrl { get; init; }

    /// <summary>The promotion description, when present.</summary>
    public string? Description { get; init; }

    /// <summary>The background color of the promotion, when present.</summary>
    public string? Background { get; init; }

    /// <summary>The image position, when present.</summary>
    public string? ImagePosition { get; init; }

    /// <summary>
    /// The promotion kind, when present. Known values: <c>artists</c>, <c>playlists</c> and <c>ad</c>.
    /// </summary>
    public string? PromotionType { get; init; }

    /// <summary>The promotion start date, when present.</summary>
    public string? StartDate { get; init; }

    /// <summary>Pagination information, when present.</summary>
    public Pager? Pager { get; init; }

    /// <summary>The artists promoted by the entry, when present.</summary>
    public IReadOnlyList<Artist>? Artists { get; init; }

    /// <summary>The albums promoted by the entry, when present.</summary>
    public IReadOnlyList<Album>? Albums { get; init; }

    /// <summary>The playlists promoted by the entry, when present.</summary>
    public IReadOnlyList<FeedPromotionPlaylist>? Playlists { get; init; }

    /// <summary>Raw tag objects attached to the promotion, when present.</summary>
    public IReadOnlyList<JsonElement>? Tags { get; init; }
}

/// <summary>A playlist entry inside a <see cref="FeedPromotion"/>.</summary>
public sealed class FeedPromotionPlaylist
{
    /// <summary>The playlist, when present.</summary>
    public Playlist? Playlist { get; init; }
}
