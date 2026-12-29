namespace YandexMusic.Models.Albums;

/// <summary>Describes an album entry that has been superseded by another album.</summary>
public sealed class Deprecation
{
    /// <summary>The identifier of the album that replaces the deprecated one, when known.</summary>
    public long? TargetAlbumId { get; init; }

    /// <summary>The deprecation status reported by the API, when known.</summary>
    public string? Status { get; init; }

    /// <summary>Whether the migration to the replacement album has been completed, when known.</summary>
    public bool? Done { get; init; }
}
