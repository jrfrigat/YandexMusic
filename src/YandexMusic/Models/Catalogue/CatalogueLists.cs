using YandexMusic.Models.Albums;
using YandexMusic.Models.Landing;

namespace YandexMusic.Models.Catalogue;

/// <summary>The album identifiers of a non-music or children's category.</summary>
public sealed class CategoryAlbums
{
    /// <summary>The list title, when present.</summary>
    public string? Title { get; init; }

    /// <summary>The type used when building "from" attribution strings, when present.</summary>
    public string? TypeForFrom { get; init; }

    /// <summary>The album identifiers in the category, when present.</summary>
    public IReadOnlyList<long>? Albums { get; init; }
}

/// <summary>An editorial selection of album identifiers.</summary>
public sealed class EditorialAlbums
{
    /// <summary>The selection title, when present.</summary>
    public string? Title { get; init; }

    /// <summary>The type used when building "from" attribution strings, when present.</summary>
    public string? TypeForFrom { get; init; }

    /// <summary>The album identifiers in the selection, when present.</summary>
    public IReadOnlyList<long>? Entities { get; init; }
}

/// <summary>An editorial selection of playlists.</summary>
public sealed class EditorialPlaylists
{
    /// <summary>The selection title, when present.</summary>
    public string? Title { get; init; }

    /// <summary>The type used when building "from" attribution strings, when present.</summary>
    public string? TypeForFrom { get; init; }

    /// <summary>The playlist references in the selection, when present.</summary>
    public IReadOnlyList<PlaylistId>? Entities { get; init; }
}

/// <summary>A chart of albums or podcasts with its ranked entries.</summary>
public sealed class AlbumChart
{
    /// <summary>The chart type, when present.</summary>
    public string? ChartType { get; init; }

    /// <summary>The type used when building "from" attribution strings, when present.</summary>
    public string? TypeForFrom { get; init; }

    /// <summary>The chart title, when present.</summary>
    public string? Title { get; init; }

    /// <summary>The chart description, when present.</summary>
    public string? Description { get; init; }

    /// <summary>The ranked chart entries, when present.</summary>
    public IReadOnlyList<AlbumChartItem>? ChartPositions { get; init; }

    /// <summary>The background image URL of the chart, when present.</summary>
    public string? BackgroundImageUrl { get; init; }

    /// <summary>The background video URL of the chart, when present.</summary>
    public string? BackgroundVideoUrl { get; init; }

    /// <summary>The background video identifier of the chart, when present.</summary>
    public string? BackgroundVideoId { get; init; }
}

/// <summary>One entry of an <see cref="AlbumChart"/>: an album and its position.</summary>
public sealed class AlbumChartItem
{
    /// <summary>The album of the entry, when present.</summary>
    public Album? Album { get; init; }

    /// <summary>The position of the album in the chart, when present.</summary>
    public ChartPosition? ChartPosition { get; init; }

    /// <summary>The identifier of the block entity data behind the entry, when present.</summary>
    public string? BlockEntityDataId { get; init; }
}

/// <summary>The position of an item in a chart and how it changed since the previous chart.</summary>
public sealed class ChartPosition
{
    /// <summary>The one-based position in the chart, when present.</summary>
    public int? Position { get; init; }

    /// <summary>The direction of the change. Known values: <c>same</c>, <c>up</c>, <c>down</c>, <c>new</c>.</summary>
    public string? Progress { get; init; }

    /// <summary>The number of positions the item moved, when present.</summary>
    public int? Shift { get; init; }
}
