namespace YandexMusic.Models.Concerts;

/// <summary>A curated selection of concerts, for example the results of a concert page link.</summary>
public sealed class ConcertDetails
{
    /// <summary>The selection title, when present.</summary>
    public string? Title { get; init; }

    /// <summary>The concerts in the selection, when present.</summary>
    public IReadOnlyList<ConcertFeedItem>? Items { get; init; }
}

/// <summary>The nearest concerts of several artists.</summary>
public sealed class ArtistsWithConcerts
{
    /// <summary>The per-artist concert entries, when present.</summary>
    public IReadOnlyList<ArtistWithConcerts>? Items { get; init; }
}

/// <summary>The upcoming concerts of one artist.</summary>
public sealed class ArtistWithConcerts
{
    /// <summary>The artist identifier, when present.</summary>
    public long? ArtistId { get; init; }

    /// <summary>The artist's concerts, when present.</summary>
    public IReadOnlyList<ConcertFeedItemData>? Concerts { get; init; }
}
