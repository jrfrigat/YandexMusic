using YandexMusic.Models.Radio;

namespace YandexMusic.Models.Search;

/// <summary>A wave shown as a search result.</summary>
public sealed class SearchWave
{
    /// <summary>The station identity, when present.</summary>
    public StationId? Id { get; init; }

    /// <summary>The wave seeds.</summary>
    public IReadOnlyList<string>? Seeds { get; init; }

    /// <summary>The wave title.</summary>
    public string? Title { get; init; }

    /// <summary>The wave subtitle.</summary>
    public string? SubTitle { get; init; }

    /// <summary>The wave accent color.</summary>
    public string? Color { get; init; }

    /// <summary>The wave image URL.</summary>
    public string? Image { get; init; }

    /// <summary>The wave agent presentation, when present.</summary>
    public WaveAgent? Agent { get; init; }
}

/// <summary>A wave shown in the best results of a mixed search.</summary>
public sealed class SearchBestWave
{
    /// <summary>The block title.</summary>
    public string? Title { get; init; }

    /// <summary>The block header.</summary>
    public string? Header { get; init; }

    /// <summary>The station identifier.</summary>
    public string? StationId { get; init; }

    /// <summary>The wave seeds.</summary>
    public IReadOnlyList<string>? Seeds { get; init; }

    /// <summary>The animation URL.</summary>
    public string? AnimationUrl { get; init; }

    /// <summary>The background image URL.</summary>
    public string? BackgroundImageUrl { get; init; }

    /// <summary>The image URL.</summary>
    public string? ImageUrl { get; init; }

    /// <summary>The compact image URL.</summary>
    public string? CompactImageUrl { get; init; }

    /// <summary>The wave colors.</summary>
    public WaveColors? Colors { get; init; }

    /// <summary>The wave agent presentation, when present.</summary>
    public WaveAgent? Agent { get; init; }
}
