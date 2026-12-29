namespace YandexMusic.Models.Disclaimers;

/// <summary>A legal disclaimer description from the disclaimer catalogue.</summary>
public sealed class DisclaimerInfo
{
    /// <summary>The disclaimer identifier.</summary>
    public string? Id { get; init; }

    /// <summary>The disclaimer kind.</summary>
    public string? Type { get; init; }

    /// <summary>The reason the disclaimer applies.</summary>
    public string? Reason { get; init; }

    /// <summary>The disclaimer title shown to the user.</summary>
    public string? Title { get; init; }

    /// <summary>The disclaimer body text.</summary>
    public string? Description { get; init; }

    /// <summary>Additional details and links for the disclaimer, when present.</summary>
    public DisclaimerDetails? Details { get; init; }
}

/// <summary>Additional text and a link shown inside a disclaimer.</summary>
public sealed class DisclaimerDetails
{
    /// <summary>The additional text, when present.</summary>
    public string? Text { get; init; }

    /// <summary>The link to the full document, when present.</summary>
    public string? Url { get; init; }
}
