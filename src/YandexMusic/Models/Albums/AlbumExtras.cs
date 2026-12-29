namespace YandexMusic.Models.Albums;

/// <summary>
/// Related materials attached to an album page. The API sends them for podcasts and audiobooks;
/// music albums usually have an empty payload.
/// </summary>
public sealed class AlbumRelatedContent
{
    /// <summary>The related content blocks, in display order.</summary>
    public IReadOnlyList<AlbumRelatedContentBlock>? Blocks { get; init; }
}

/// <summary>A single block of related album content, for example a list of similar releases.</summary>
public sealed class AlbumRelatedContentBlock
{
    /// <summary>The block identifier, when present.</summary>
    public string? Id { get; init; }

    /// <summary>The block type, when present.</summary>
    public string? Type { get; init; }

    /// <summary>The block title, when present.</summary>
    public string? Title { get; init; }

    /// <summary>The albums shown in the block, when present.</summary>
    public IReadOnlyList<Album>? Albums { get; init; }

    /// <summary>The identifiers of the authors whose releases are shown, when present.</summary>
    public IReadOnlyList<long>? AuthorIds { get; init; }

    /// <summary>The category identifier of the block, when present.</summary>
    public string? CategoryId { get; init; }
}

/// <summary>The same album on external streaming services.</summary>
public sealed class ExternalStreamingLinks
{
    /// <summary>The album identifier, when present.</summary>
    public long? AlbumId { get; init; }

    /// <summary>The links to the album on external services, when present.</summary>
    public IReadOnlyList<ExternalStreamingLink>? Links { get; init; }
}

/// <summary>A link to an album on one external streaming service.</summary>
public sealed class ExternalStreamingLink
{
    /// <summary>The streaming service the link points to, when present.</summary>
    public ExternalStreamingService? Service { get; init; }

    /// <summary>The album page URL on the service, when present.</summary>
    public string? Url { get; init; }
}

/// <summary>A streaming service referenced by an <see cref="ExternalStreamingLink"/>.</summary>
public sealed class ExternalStreamingService
{
    /// <summary>The service display name, when present.</summary>
    public string? Name { get; init; }

    /// <summary>The service logo URL, when present.</summary>
    public string? LogoUrl { get; init; }
}
