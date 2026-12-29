namespace YandexMusic.Models.Artists;

/// <summary>Describes an artist entry that has been superseded by another artist.</summary>
public sealed class ArtistDeprecation
{
    /// <summary>The identifier of the artist that replaces the deprecated one, when known.</summary>
    public long? TargetArtistId { get; init; }
}

/// <summary>An additional action button shown on an artist page.</summary>
public sealed class ArtistExtraAction
{
    /// <summary>The action type.</summary>
    public string? Type { get; init; }

    /// <summary>The button label.</summary>
    public string? Title { get; init; }

    /// <summary>The button color, in HEX.</summary>
    public string? Color { get; init; }

    /// <summary>The URL the button opens.</summary>
    public string? Url { get; init; }

    /// <summary>Whether the link opens in the in-app browser.</summary>
    public bool? ViewBrowser { get; init; }
}

/// <summary>A vinyl record release of an artist available for purchase.</summary>
public sealed class Vinyl
{
    /// <summary>The product page URL.</summary>
    public string Url { get; init; } = string.Empty;

    /// <summary>The release title.</summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>The release year.</summary>
    public int Year { get; init; }

    /// <summary>The price in the store currency.</summary>
    public long Price { get; init; }

    /// <summary>The media format (for example <c>LP</c>).</summary>
    public string Media { get; init; } = string.Empty;

    /// <summary>The marketplace offer identifier.</summary>
    public long OfferId { get; init; }

    /// <summary>The identifiers of the artists credited on the release.</summary>
    public IReadOnlyList<long> ArtistIds { get; init; } = [];

    /// <summary>The cover image URL, when present.</summary>
    public string? Picture { get; init; }
}
