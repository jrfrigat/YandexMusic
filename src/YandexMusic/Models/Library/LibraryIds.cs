namespace YandexMusic.Models.Library;

/// <summary>
/// Identifiers of everything in the user's collection, grouped by section. The inner dictionaries
/// map entity identifiers to their versions or counts as reported by the API.
/// </summary>
public sealed class LibraryIds
{
    /// <summary>The default library section, when present.</summary>
    public IReadOnlyDictionary<string, long>? DefaultLibrary { get; init; }

    /// <summary>The general library section, when present.</summary>
    public IReadOnlyDictionary<string, long>? Library { get; init; }

    /// <summary>The artists section, when present.</summary>
    public IReadOnlyDictionary<string, long>? Artists { get; init; }

    /// <summary>The albums section, when present.</summary>
    public IReadOnlyDictionary<string, long>? Albums { get; init; }

    /// <summary>The playlists section, when present.</summary>
    public IReadOnlyDictionary<string, long>? Playlists { get; init; }

    /// <summary>The users section, when present.</summary>
    public IReadOnlyDictionary<string, long>? Users { get; init; }

    /// <summary>The genres section, when present.</summary>
    public IReadOnlyDictionary<string, long>? Genres { get; init; }

    /// <summary>The labels section, when present.</summary>
    public IReadOnlyDictionary<string, long>? Labels { get; init; }
}

/// <summary>A page of a user's liked albums.</summary>
public sealed class LikedAlbumsPage
{
    /// <summary>The albums on the page.</summary>
    public IReadOnlyList<Like>? Albums { get; init; }

    /// <summary>The pagination information, when present.</summary>
    public Pager? Pager { get; init; }
}

/// <summary>A page of a user's liked artists.</summary>
public sealed class LikedArtistsPage
{
    /// <summary>The artists on the page.</summary>
    public IReadOnlyList<Like>? Artists { get; init; }

    /// <summary>The pagination information, when present.</summary>
    public Pager? Pager { get; init; }
}
