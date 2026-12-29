using System.Text.Json.Serialization;
using YandexMusic.Serialization;

namespace YandexMusic.Models;

/// <summary>An external video attached to an artist or a search result.</summary>
public sealed class Video
{
    /// <summary>The video title.</summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>The video cover image URL, when present.</summary>
    public string? Cover { get; init; }

    /// <summary>The embeddable player URL, when present.</summary>
    public string? EmbedUrl { get; init; }

    /// <summary>The hosting provider name (for example <c>youtube</c>), when present.</summary>
    public string? Provider { get; init; }

    /// <summary>The identifier of the video at the provider, when present.</summary>
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? ProviderVideoId { get; init; }

    /// <summary>The public YouTube URL, when present.</summary>
    public string? YoutubeUrl { get; init; }

    /// <summary>The thumbnail image URL, when present.</summary>
    public string? ThumbnailUrl { get; init; }

    /// <summary>The video duration, in seconds, when present.</summary>
    public int? Duration { get; init; }

    /// <summary>The description text, when present.</summary>
    public string? Text { get; init; }

    /// <summary>The HTML snippet that auto-plays the video player, when present.</summary>
    public string? HtmlAutoPlayVideoPlayer { get; init; }

    /// <summary>The regions the video is available in, when restricted.</summary>
    public IReadOnlyList<string>? Regions { get; init; }
}
