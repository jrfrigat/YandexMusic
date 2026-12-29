using YandexMusic.Models.Albums;
using YandexMusic.Models.Playlists;
using YandexMusic.Models.Tracks;

namespace YandexMusic.Models.Catalogue;

/// <summary>The new-episodes section of podcasts: a title and its blocks.</summary>
public sealed class NewEpisodes
{
    /// <summary>The section title, when present.</summary>
    public string? Title { get; init; }

    /// <summary>The blocks of new episodes, in display order.</summary>
    public IReadOnlyList<NewEpisodesBlock>? Blocks { get; init; }
}

/// <summary>A block of new podcast episodes.</summary>
public sealed class NewEpisodesBlock
{
    /// <summary>The block identifier.</summary>
    public string? Id { get; init; }

    /// <summary>The block title, when present.</summary>
    public string? Title { get; init; }

    /// <summary>The block type, when present.</summary>
    public string? Type { get; init; }

    /// <summary>The type used when building "from" attribution strings, when present.</summary>
    public string? TypeForFrom { get; init; }

    /// <summary>The entities shown in the block, in display order.</summary>
    public IReadOnlyList<NewEpisodesEntity>? Entities { get; init; }
}

/// <summary>A podcast and/or an episode track inside a <see cref="NewEpisodesBlock"/>.</summary>
public sealed class NewEpisodesEntity
{
    /// <summary>The entity type, when present.</summary>
    public string? Type { get; init; }

    /// <summary>The podcast playlist, when present.</summary>
    public Playlist? Playlist { get; init; }

    /// <summary>The episode track, when present.</summary>
    public Track? Track { get; init; }
}

/// <summary>The "continue listening" block of books and podcasts.</summary>
public sealed class ContinueListen
{
    /// <summary>The bookshelf summary card, when present.</summary>
    public ContinueListenShelf? Bookshelf { get; init; }

    /// <summary>The new-episodes summary card, when present.</summary>
    public ContinueListenShelf? NewEpisodes { get; init; }

    /// <summary>The last played item, when present.</summary>
    public ContinueListenItem? LastPlayed { get; init; }
}

/// <summary>A summary card inside the "continue listening" block.</summary>
public sealed class ContinueListenShelf
{
    /// <summary>The card title, when present.</summary>
    public string? Title { get; init; }

    /// <summary>The number of books, when present.</summary>
    public int? BookCount { get; init; }

    /// <summary>The number of podcasts, when present.</summary>
    public int? PodcastCount { get; init; }

    /// <summary>The number of new episodes, when present.</summary>
    public int? TrackCount { get; init; }

    /// <summary>The cover images of the card, when present.</summary>
    public IReadOnlyList<Cover>? Covers { get; init; }

    /// <summary>The action triggered when the card is tapped, when present.</summary>
    public SkeletonViewAllAction? Action { get; init; }
}

/// <summary>The last played item of the "continue listening" block.</summary>
public sealed class ContinueListenItem
{
    /// <summary>The item type, when present.</summary>
    public string? Type { get; init; }

    /// <summary>The item payload, when present.</summary>
    public ContinueListenItemData? Data { get; init; }
}

/// <summary>The payload of a <see cref="ContinueListenItem"/>.</summary>
public sealed class ContinueListenItemData
{
    /// <summary>The book or podcast album, when present.</summary>
    public Album? Album { get; init; }

    /// <summary>The playlist, when present.</summary>
    public Playlist? Playlist { get; init; }

    /// <summary>The track or episode, when present.</summary>
    public Track? Track { get; init; }

    /// <summary>The total duration of the media, in seconds, when present.</summary>
    public int? DurationTotal { get; init; }

    /// <summary>The remaining duration of the media, in seconds, when present.</summary>
    public int? DurationLeft { get; init; }
}

/// <summary>The description block of a book or podcast.</summary>
public sealed class NonMusicAbout
{
    /// <summary>The title of the book or podcast, when present.</summary>
    public string? Title { get; init; }

    /// <summary>The description, when present.</summary>
    public string? Description { get; init; }

    /// <summary>The cover image, when present.</summary>
    public Cover? Cover { get; init; }

    /// <summary>The number of likes (podcasts), when present.</summary>
    public int? LikesCount { get; init; }

    /// <summary>The content warning, when present.</summary>
    public string? ContentWarning { get; init; }

    /// <summary>The content restrictions, when present.</summary>
    public ContentRestrictions? ContentRestrictions { get; init; }

    /// <summary>The authors and performers (books), when present.</summary>
    public IReadOnlyList<NonMusicAboutArtist>? Artists { get; init; }
}

/// <summary>An author or performer listed in a <see cref="NonMusicAbout"/> block.</summary>
public sealed class NonMusicAboutArtist
{
    /// <summary>The artist name, when present.</summary>
    public string? Name { get; init; }
}

/// <summary>The short description block of a podcast episode.</summary>
public sealed class NonMusicEpisodeAbout
{
    /// <summary>The short episode description, when present.</summary>
    public string? ShortDescription { get; init; }
}
