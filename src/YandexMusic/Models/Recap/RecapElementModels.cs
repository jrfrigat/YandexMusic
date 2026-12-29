namespace YandexMusic.Models.Recap;

/// <summary>An animation directive of a recap slide element.</summary>
public sealed class RecapAnimation
{
    /// <summary>The animation kind.</summary>
    public string? Type { get; init; }

    /// <summary>The delay before the animation starts, in milliseconds.</summary>
    public int? DelayMs { get; init; }

    /// <summary>How long the animation runs, in milliseconds.</summary>
    public int? DurationMs { get; init; }
}

/// <summary>The background of a recap slide or state: an image, a video or both.</summary>
public sealed class RecapBackground
{
    /// <summary>The background image URL.</summary>
    public string? BgImageUrl { get; init; }

    /// <summary>The background video URL.</summary>
    public string? VideoUrl { get; init; }

    /// <summary>The background video identifier.</summary>
    public string? VideoId { get; init; }

    /// <summary>The hash of the video's first frame thumbnail.</summary>
    public string? FirstFrameThumbHash { get; init; }

    /// <summary>The URL of the video's first frame.</summary>
    public string? FirstFrameVideoUrl { get; init; }

    /// <summary>The URL of the video's last frame.</summary>
    public string? LastFrameVideoUrl { get; init; }

    /// <summary>Whether the background plays with sound.</summary>
    public bool? WithSound { get; init; }

    /// <summary>Whether the background uses the personal accent color.</summary>
    public bool? WithPersonalColor { get; init; }

    /// <summary>Whether the background video loops.</summary>
    public bool? VideoLoopEnabled { get; init; }
}

/// <summary>A video segment played within a recap slide state.</summary>
public sealed class RecapVideo
{
    /// <summary>The video kind.</summary>
    public string? Type { get; init; }

    /// <summary>The playback start offset, in milliseconds.</summary>
    public int? FromMs { get; init; }

    /// <summary>The playback end offset, in milliseconds.</summary>
    public int? ToMs { get; init; }

    /// <summary>The current playback position, in milliseconds.</summary>
    public int? PositionMs { get; init; }

    /// <summary>The URL of the start image.</summary>
    public string? StartImageUrl { get; init; }

    /// <summary>The URL of the end image.</summary>
    public string? EndImageUrl { get; init; }
}

/// <summary>The entry animation played when returning backwards to a recap state.</summary>
public sealed class RecapBackwardEntry
{
    /// <summary>The entry kind.</summary>
    public string? Type { get; init; }

    /// <summary>The animation played on entry, when present.</summary>
    public RecapAnimation? Animation { get; init; }

    /// <summary>The video played on entry, when present.</summary>
    public RecapVideo? Video { get; init; }
}

/// <summary>A font size definition with its bounds for a recap text block.</summary>
public sealed class RecapFontSize
{
    /// <summary>The size unit kind.</summary>
    public string? Type { get; init; }

    /// <summary>The nominal font size.</summary>
    public double? Value { get; init; }

    /// <summary>The minimum font size.</summary>
    public double? Min { get; init; }

    /// <summary>The maximum font size.</summary>
    public double? Max { get; init; }
}

/// <summary>The typography style of a recap text block.</summary>
public sealed class RecapTextStyle
{
    /// <summary>The font family name.</summary>
    public string? Font { get; init; }

    /// <summary>The font size definition, when present.</summary>
    public RecapFontSize? FontSize { get; init; }

    /// <summary>The line height multiplier.</summary>
    public double? LineHeightMultiplier { get; init; }

    /// <summary>The horizontal text alignment.</summary>
    public string? TextAlign { get; init; }

    /// <summary>The text color, in HEX.</summary>
    public string? Color { get; init; }
}

/// <summary>An image element of a recap: its URL, mask, background and shape.</summary>
public sealed class RecapImage
{
    /// <summary>The image kind.</summary>
    public string? Type { get; init; }

    /// <summary>The image URL template.</summary>
    public string? Cover { get; init; }

    /// <summary>The mask applied to the image, when present.</summary>
    public string? CoverMask { get; init; }

    /// <summary>The background behind the image, when present.</summary>
    public string? CoverBackground { get; init; }

    /// <summary>The shape of the image frame, when present.</summary>
    public string? Shape { get; init; }
}

/// <summary>A rectangle placed within a recap layout, in relative coordinates and size.</summary>
public sealed class RecapRectangle
{
    /// <summary>The horizontal position.</summary>
    public double? X { get; init; }

    /// <summary>The vertical position.</summary>
    public double? Y { get; init; }

    /// <summary>The layer order.</summary>
    public double? Z { get; init; }

    /// <summary>The rectangle width.</summary>
    public double? Width { get; init; }

    /// <summary>The rectangle height.</summary>
    public double? Height { get; init; }
}

/// <summary>An image placed in a collage at a rectangle.</summary>
public sealed class RecapCollageImage
{
    /// <summary>The placement rectangle.</summary>
    public RecapRectangle? Rectangle { get; init; }

    /// <summary>The image itself.</summary>
    public RecapImage? Image { get; init; }
}

/// <summary>The layout kind of a recap content block.</summary>
public sealed class RecapLayout
{
    /// <summary>The layout kind.</summary>
    public string? Type { get; init; }
}

/// <summary>The margins around a recap block, in layout units.</summary>
public sealed class RecapMargin
{
    /// <summary>The left margin.</summary>
    public double? Left { get; init; }

    /// <summary>The right margin.</summary>
    public double? Right { get; init; }

    /// <summary>The top margin.</summary>
    public double? Top { get; init; }

    /// <summary>The bottom margin.</summary>
    public double? Bottom { get; init; }
}

/// <summary>Per-slide metadata: the slide color and the animation delay.</summary>
public sealed class RecapMeta
{
    /// <summary>The slide color, in HEX.</summary>
    public string? Color { get; init; }

    /// <summary>The animation delay.</summary>
    public double? AnimationDelay { get; init; }
}

/// <summary>The recap logos for the available card and screen orientations.</summary>
public sealed class RecapLogos
{
    /// <summary>The card logo URL, when present.</summary>
    public string? Card { get; init; }

    /// <summary>The portrait logo URL, when present.</summary>
    public string? Portrait { get; init; }

    /// <summary>The landscape logo URL, when present.</summary>
    public string? Landscape { get; init; }
}

/// <summary>The size of a recap element, with its unit kind.</summary>
public sealed class RecapSize
{
    /// <summary>The size unit kind.</summary>
    public string? Type { get; init; }

    /// <summary>The element width.</summary>
    public double? Width { get; init; }

    /// <summary>The element height.</summary>
    public double? Height { get; init; }
}

/// <summary>The disclaimer shown on a recap slide.</summary>
public sealed class RecapDisclaimer
{
    /// <summary>The disclaimer text.</summary>
    public string? Text { get; init; }

    /// <summary>The disclaimer text color, in HEX.</summary>
    public string? TextColor { get; init; }
}

/// <summary>A text block shown in the recap content data.</summary>
public sealed class RecapText
{
    /// <summary>The text title.</summary>
    public string? Title { get; init; }

    /// <summary>The text subtitle.</summary>
    public string? Subtitle { get; init; }

    /// <summary>The size variant of the text.</summary>
    public string? Size { get; init; }
}

/// <summary>A statistics item shown on a recap slide.</summary>
public sealed class RecapStatsItem
{
    /// <summary>The statistic title.</summary>
    public string? Title { get; init; }

    /// <summary>The statistic subtitle.</summary>
    public string? Subtitle { get; init; }

    /// <summary>The statistic image, when present.</summary>
    public RecapImage? Image { get; init; }
}

/// <summary>A single user action allowed during a recap transition.</summary>
public sealed class RecapUserAction
{
    /// <summary>The action kind.</summary>
    public string? Type { get; init; }
}

/// <summary>The user actions allowed during a recap slide transition.</summary>
public sealed class RecapUserActions
{
    /// <summary>The action allowed when moving forward.</summary>
    public RecapUserAction? Forward { get; init; }

    /// <summary>The action allowed when moving backward.</summary>
    public RecapUserAction? Backward { get; init; }
}
