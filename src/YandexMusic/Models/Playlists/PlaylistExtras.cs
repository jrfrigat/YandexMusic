namespace YandexMusic.Models.Playlists;

/// <summary>Marks a playlist that was generated for a specific listener.</summary>
public sealed class MadeFor
{
    /// <summary>The listener the playlist was made for, when present.</summary>
    public User? UserInfo { get; init; }

    /// <summary>The listener's name declined in the grammatical cases, when present.</summary>
    public CaseForms? CaseForms { get; init; }
}

/// <summary>Playback statistics shown on a playlist page.</summary>
public sealed class PlayCounter
{
    /// <summary>The counter value.</summary>
    public int Value { get; init; }

    /// <summary>The counter description.</summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>Whether the counter was updated recently.</summary>
    public bool Updated { get; init; }
}

/// <summary>Describes why a playlist is absent from a user's playlist list.</summary>
public sealed class PlaylistAbsence
{
    /// <summary>The playlist kind.</summary>
    public long Kind { get; init; }

    /// <summary>The reason the playlist is absent.</summary>
    public string Reason { get; init; } = string.Empty;
}

/// <summary>Whether a playlist is currently available.</summary>
public sealed class PlaylistAvailability
{
    /// <summary>Whether the playlist is available, when reported.</summary>
    public bool? Available { get; init; }
}

/// <summary>Listener-specific playback data attached to a personal playlist.</summary>
public sealed class PlaylistPersonalData
{
    /// <summary>Whether the listener has played the playlist before.</summary>
    public bool? EverPlayed { get; init; }

    /// <summary>The cover without text overlay, when available.</summary>
    public Cover? CoverWithoutText { get; init; }

    /// <summary>The URL part identifying the playlist page, when present.</summary>
    public string? UrlPart { get; init; }
}

/// <summary>A contest attached to a playlist.</summary>
public sealed class Contest
{
    /// <summary>The contest identifier.</summary>
    public string ContestId { get; init; } = string.Empty;

    /// <summary>The contest status.</summary>
    public string Status { get; init; } = string.Empty;

    /// <summary>Whether the user may edit the contest entry.</summary>
    public bool CanEdit { get; init; }

    /// <summary>When the entry was submitted, when known.</summary>
    public string? Sent { get; init; }

    /// <summary>When the entry was withdrawn, when known.</summary>
    public string? Withdrawn { get; init; }
}

/// <summary>Branding styling of a promotional playlist page.</summary>
public sealed class Brand
{
    /// <summary>The brand image URL.</summary>
    public string Image { get; init; } = string.Empty;

    /// <summary>The page background color.</summary>
    public string Background { get; init; } = string.Empty;

    /// <summary>The brand reference identifier.</summary>
    public string Reference { get; init; } = string.Empty;

    /// <summary>The tracking pixel URLs.</summary>
    public IReadOnlyList<string> Pixels { get; init; } = [];

    /// <summary>The page theme color.</summary>
    public string Theme { get; init; } = string.Empty;

    /// <summary>The playlist theme color.</summary>
    public string PlaylistTheme { get; init; } = string.Empty;

    /// <summary>The button label.</summary>
    public string Button { get; init; } = string.Empty;
}

/// <summary>Open Graph metadata of a playlist page.</summary>
public sealed class OpenGraphData
{
    /// <summary>The Open Graph title.</summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>The Open Graph description.</summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>The Open Graph image, when present.</summary>
    public Cover? Image { get; init; }
}
