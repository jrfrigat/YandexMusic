using System.Text.Json.Serialization;

namespace YandexMusic.Models.RadioRegions;

/// <summary>The regions where broadcast (FM) radio is available.</summary>
public sealed class RadioRegions
{
    /// <summary>The regions in the order the API presents them.</summary>
    public IReadOnlyList<RadioRegion>? Regions { get; init; }
}

/// <summary>A region where broadcast radio is available.</summary>
public sealed class RadioRegion
{
    /// <summary>The URL-safe region identifier.</summary>
    public string? Slug { get; init; }

    /// <summary>The display name of the region.</summary>
    public string? Name { get; init; }

    /// <summary>A comment or description shown with the region.</summary>
    public string? Comment { get; init; }

    /// <summary>Whether the region is pinned to the top of the list.</summary>
    [JsonPropertyName("isPinned")]
    public bool? IsPinned { get; init; }
}

/// <summary>The broadcast radio region the server has picked for the current user.</summary>
public sealed class RadioUserRegion
{
    /// <summary>The region, when the server determined one.</summary>
    public RadioRegion? Region { get; init; }
}
