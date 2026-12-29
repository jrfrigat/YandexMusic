using YandexMusic.Models.Albums;
using YandexMusic.Models.Tracks;

namespace YandexMusic.Models.Catalogue;

/// <summary>A bookshelf page with its entities and paginator.</summary>
public sealed class Bookshelf
{
    /// <summary>The bookshelf title, when present.</summary>
    public string? Title { get; init; }

    /// <summary>The type used when building "from" attribution strings, when present.</summary>
    public string? TypeForFrom { get; init; }

    /// <summary>The books and podcasts on the shelf, in display order.</summary>
    public IReadOnlyList<BookshelfEntity>? Entities { get; init; }

    /// <summary>Pagination information, when present.</summary>
    public Pager? Pager { get; init; }
}

/// <summary>A block of a bookshelf overview.</summary>
public sealed class BookshelfBlock
{
    /// <summary>The block identifier.</summary>
    public string? Id { get; init; }

    /// <summary>The block title, when present.</summary>
    public string? Title { get; init; }

    /// <summary>The block type, when present.</summary>
    public string? Type { get; init; }

    /// <summary>The type used when building "from" attribution strings, when present.</summary>
    public string? TypeForFrom { get; init; }

    /// <summary>The URL that opens the full list of the block, when present.</summary>
    public string? ViewAllUrl { get; init; }

    /// <summary>The URL scheme used for <see cref="ViewAllUrl"/>, when present.</summary>
    public string? ViewAllUrlScheme { get; init; }

    /// <summary>The books and podcasts shown in the block, in display order.</summary>
    public IReadOnlyList<BookshelfEntity>? Entities { get; init; }
}

/// <summary>One entity on a bookshelf: an album (book or podcast) and/or a track (episode).</summary>
public sealed class BookshelfEntity
{
    /// <summary>The entity type, when present.</summary>
    public string? Type { get; init; }

    /// <summary>The book or podcast album, when present.</summary>
    public Album? Album { get; init; }

    /// <summary>The episode track, when present.</summary>
    public Track? Track { get; init; }

    /// <summary>The date the entity was last listened to, when present.</summary>
    public string? ListeningDate { get; init; }
}

/// <summary>The overview of the user's bookshelf: a title and summary blocks.</summary>
public sealed class BookshelfOverview
{
    /// <summary>The overview title, when present.</summary>
    public string? Title { get; init; }

    /// <summary>The summary blocks of the bookshelf, in display order.</summary>
    public IReadOnlyList<BookshelfBlock>? Blocks { get; init; }
}
