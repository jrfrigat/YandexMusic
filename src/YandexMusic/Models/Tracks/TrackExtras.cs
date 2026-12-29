using System.Text.Json.Serialization;
using YandexMusic.Serialization;

namespace YandexMusic.Models.Tracks;

/// <summary>A span of a lyrics line matched by poetry-lover processing.</summary>
public sealed class PoetryLoverMatch
{
    /// <summary>The character offset where the match begins.</summary>
    public int Begin { get; init; }

    /// <summary>The character offset where the match ends.</summary>
    public int End { get; init; }

    /// <summary>The lyrics line number.</summary>
    public int Line { get; init; }
}

/// <summary>Gain normalization applied to a track.</summary>
public sealed class Normalization
{
    /// <summary>The gain to apply, in decibels.</summary>
    public double Gain { get; init; }

    /// <summary>The peak level of the track.</summary>
    public int Peak { get; init; }
}

/// <summary>Library metadata of a track (album name, number, year and credits).</summary>
public sealed class MetaData
{
    /// <summary>The album title.</summary>
    public string? Album { get; init; }

    /// <summary>The volume (disc) number.</summary>
    public int? Volume { get; init; }

    /// <summary>The release year.</summary>
    public int? Year { get; init; }

    /// <summary>The track number within the volume.</summary>
    public int? Number { get; init; }

    /// <summary>The genre name.</summary>
    public string? Genre { get; init; }

    /// <summary>The lyricist credit.</summary>
    public string? Lyricist { get; init; }

    /// <summary>The track version qualifier.</summary>
    public string? Version { get; init; }

    /// <summary>The composer credit.</summary>
    public string? Composer { get; init; }
}

/// <summary>Parameters of the short smart preview of a track.</summary>
public sealed class SmartPreviewParams
{
    /// <summary>The preview duration, in milliseconds.</summary>
    public long? DurationMs { get; init; }

    /// <summary>The fade envelope applied to the preview, when present.</summary>
    public Fade? Fade { get; init; }
}

/// <summary>A video attached to a track supplement (for example a live or lyric video).</summary>
public sealed class VideoSupplement
{
    /// <summary>The video cover image URL.</summary>
    public string Cover { get; init; } = string.Empty;

    /// <summary>The hosting provider name.</summary>
    public string Provider { get; init; } = string.Empty;

    /// <summary>The video title, when present.</summary>
    public string? Title { get; init; }

    /// <summary>The identifier of the video at the provider, when present.</summary>
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? ProviderVideoId { get; init; }

    /// <summary>The public video URL, when present.</summary>
    public string? Url { get; init; }

    /// <summary>The embeddable player URL, when present.</summary>
    public string? EmbedUrl { get; init; }

    /// <summary>The HTML embed snippet, when present.</summary>
    public string? Embed { get; init; }
}
