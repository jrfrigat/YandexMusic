using System.Text.Json;
using YandexMusic.Models.Albums;
using YandexMusic.Models.Playlists;
using YandexMusic.Models.Radio;

namespace YandexMusic.Models.Catalogue;

/// <summary>A catalogue page of books and podcasts (or of the children's section): a title and its content blocks.</summary>
public sealed class Catalogue
{
    /// <summary>The catalogue title, when present.</summary>
    public string? Title { get; init; }

    /// <summary>The content blocks of the catalogue, in display order.</summary>
    public IReadOnlyList<CatalogueBlock>? Blocks { get; init; }

    /// <summary>Whether the RUP (recommendation) engine support is enabled, when reported.</summary>
    public bool? RupEnabled { get; init; }
}

/// <summary>A single block of a <see cref="Catalogue"/> with its entities.</summary>
public sealed class CatalogueBlock
{
    /// <summary>The block identifier.</summary>
    public string? Id { get; init; }

    /// <summary>The block title, when present.</summary>
    public string? Title { get; init; }

    /// <summary>The block description, when present.</summary>
    public string? Description { get; init; }

    /// <summary>The block type.</summary>
    public string? Type { get; init; }

    /// <summary>The type used when building "from" attribution strings, when present.</summary>
    public string? TypeForFrom { get; init; }

    /// <summary>The URL that opens the full list of the block, when present.</summary>
    public string? ViewAllUrl { get; init; }

    /// <summary>The URL scheme used for <see cref="ViewAllUrl"/>, when present.</summary>
    public string? ViewAllUrlScheme { get; init; }

    /// <summary>The entities shown in the block, in display order.</summary>
    public IReadOnlyList<CatalogueBlockEntity>? Entities { get; init; }
}

/// <summary>
/// A single entity of a catalogue block. The shape of <see cref="Data"/> depends on
/// <see cref="Type"/>: <c>album</c> (<see cref="Album"/>),
/// <c>album-chart-item</c> (<see cref="AlbumChartItem"/>), <c>bookmate-banner-entity</c>
/// (<see cref="CatalogueBanner"/>), <c>category</c> (<see cref="CatalogueCategory"/>),
/// <c>client-widget</c> (<see cref="CatalogueWidget"/>), <c>menu-item-album</c>,
/// <c>menu-item-playlist</c>, <c>my-bookshelf</c>, <c>new-episodes</c> (<see cref="CatalogueMenuItem"/>),
/// <c>menu-tab-entity</c> (<see cref="CatalogueMenuTab"/>), <c>playlist</c>
/// (<see cref="Playlist"/>), <c>promotion</c> (<see cref="CataloguePromotion"/>)
/// or <c>station</c> (<see cref="CatalogueStation"/>). Unknown types carry their raw payload.
/// </summary>
public sealed class CatalogueBlockEntity
{
    /// <summary>The entity identifier.</summary>
    public string? Id { get; init; }

    /// <summary>The entity type used to interpret <see cref="Data"/>.</summary>
    public string? Type { get; init; }

    /// <summary>The entity payload; the concrete model depends on <see cref="Type"/>.</summary>
    public JsonElement? Data { get; init; }
}

/// <summary>A banner entity of a catalogue block (the Bookmate banner).</summary>
public sealed class CatalogueBanner
{
    /// <summary>The banner text.</summary>
    public string? Text { get; init; }

    /// <summary>The label of the banner action button, when present.</summary>
    public string? ButtonText { get; init; }

    /// <summary>The URL the banner action opens, when present.</summary>
    public string? Url { get; init; }

    /// <summary>The URL scheme used for <see cref="Url"/>, when present.</summary>
    public string? UrlScheme { get; init; }

    /// <summary>The identifier of the block entity data behind the banner, when present.</summary>
    public string? BlockEntityDataId { get; init; }
}

/// <summary>A category entity of a catalogue: the entry point to a category page.</summary>
public sealed class CatalogueCategory
{
    /// <summary>The category identifier.</summary>
    public string? CategoryId { get; init; }

    /// <summary>The category title.</summary>
    public string? Title { get; init; }

    /// <summary>The URL the category opens, when present.</summary>
    public string? Url { get; init; }

    /// <summary>The URL scheme used for <see cref="Url"/>, when present.</summary>
    public string? UrlScheme { get; init; }

    /// <summary>The text color in HEX, when present.</summary>
    public string? TextColor { get; init; }

    /// <summary>The text background color in HEX, when present.</summary>
    public string? TextBackgroundColor { get; init; }

    /// <summary>The background image URI template, when present.</summary>
    public string? BackgroundImageUri { get; init; }

    /// <summary>Whether the background image carries text, when reported.</summary>
    public bool? HasBackgroundImageText { get; init; }

    /// <summary>The title spoken by the voice assistant, when present.</summary>
    public string? VoiceTitle { get; init; }

    /// <summary>The identifier of the block entity data behind the category, when present.</summary>
    public string? BlockEntityDataId { get; init; }
}

/// <summary>A menu item entity of a catalogue block, with its cover images.</summary>
public sealed class CatalogueMenuItem
{
    /// <summary>The menu item title.</summary>
    public string? Title { get; init; }

    /// <summary>The cover image URIs of the item, when present.</summary>
    public IReadOnlyList<string>? Covers { get; init; }

    /// <summary>The identifier of the block entity data behind the item, when present.</summary>
    public string? BlockEntityDataId { get; init; }
}

/// <summary>A tab entity of the catalogue menu.</summary>
public sealed class CatalogueMenuTab
{
    /// <summary>The tab identifier.</summary>
    public string? Id { get; init; }

    /// <summary>The tab title.</summary>
    public string? Title { get; init; }

    /// <summary>The tab type, when present.</summary>
    public string? Type { get; init; }

    /// <summary>The URL the tab opens, when present.</summary>
    public string? Url { get; init; }

    /// <summary>The URL scheme used for <see cref="Url"/>, when present.</summary>
    public string? UrlScheme { get; init; }

    /// <summary>The identifier of the block entity data behind the tab, when present.</summary>
    public string? BlockEntityDataId { get; init; }
}

/// <summary>A promotional entity of a catalogue block.</summary>
public sealed class CataloguePromotion
{
    /// <summary>The promotion identifier.</summary>
    public string? PromoId { get; init; }

    /// <summary>The promotion title.</summary>
    public string? Title { get; init; }

    /// <summary>The promotion subtitle, when present.</summary>
    public string? Subtitle { get; init; }

    /// <summary>The promotion heading, when present.</summary>
    public string? Heading { get; init; }

    /// <summary>The URL the promotion opens, when present.</summary>
    public string? Url { get; init; }

    /// <summary>The URL scheme used for <see cref="Url"/>, when present.</summary>
    public string? UrlScheme { get; init; }

    /// <summary>The promotion image URL, when present.</summary>
    public string? Image { get; init; }

    /// <summary>The identifier of the block entity data behind the promotion, when present.</summary>
    public string? BlockEntityDataId { get; init; }
}

/// <summary>A radio station entity of a catalogue block.</summary>
public sealed class CatalogueStation
{
    /// <summary>The station identity (type and tag), when present.</summary>
    public StationId? Id { get; init; }

    /// <summary>The station together with its tunable settings, when present.</summary>
    public StationResult? Data { get; init; }

    /// <summary>The identifier of the block entity data behind the station, when present.</summary>
    public string? BlockEntityDataId { get; init; }
}

/// <summary>A client widget entity of a catalogue block.</summary>
public sealed class CatalogueWidget
{
    /// <summary>The widget type.</summary>
    public string? Type { get; init; }

    /// <summary>The widget title, when present.</summary>
    public string? Title { get; init; }

    /// <summary>The widget subtitle, when present.</summary>
    public string? Subtitle { get; init; }

    /// <summary>The widget body text, when present.</summary>
    public string? Text { get; init; }

    /// <summary>The image path of the widget, when present.</summary>
    public string? ImagePath { get; init; }

    /// <summary>The identifier of the block entity data behind the widget, when present.</summary>
    public string? BlockEntityDataId { get; init; }
}
