using YandexMusic.Models;

namespace YandexMusic.Models.Recap;

/// <summary>A block inside the recap content: text, an image, a collage or a footer element.</summary>
public sealed class RecapBlock
{
    /// <summary>The block kind.</summary>
    public string? Type { get; init; }

    /// <summary>The block text, when present.</summary>
    public string? Text { get; init; }

    /// <summary>The maximum number of lines shown, when present.</summary>
    public int? MaxLines { get; init; }

    /// <summary>The text style of the block, when present.</summary>
    public RecapTextStyle? TextStyle { get; init; }

    /// <summary>The counter value shown by the block, when present.</summary>
    public int? Value { get; init; }

    /// <summary>The single image of the block, when present.</summary>
    public RecapImage? Image { get; init; }

    /// <summary>The multiple images of the block, when present.</summary>
    public IReadOnlyList<RecapImage>? Images { get; init; }

    /// <summary>The declared size of the block, when present.</summary>
    public RecapSize? Size { get; init; }

    /// <summary>How the block is scaled.</summary>
    public string? ScaleType { get; init; }

    /// <summary>The horizontal alignment of the block.</summary>
    public string? HorizontalAlignment { get; init; }

    /// <summary>The margins around the block, when present.</summary>
    public RecapMargin? Margin { get; init; }
}

/// <summary>The content of a recap action button.</summary>
public sealed class RecapButtonData
{
    /// <summary>The button title.</summary>
    public string? Title { get; init; }

    /// <summary>The message shown with the button, when present.</summary>
    public string? Message { get; init; }

    /// <summary>The action triggered by the button, when present.</summary>
    public SkeletonViewAllAction? Action { get; init; }

    /// <summary>The button background color, in HEX.</summary>
    public string? BgColor { get; init; }

    /// <summary>The title color, in HEX.</summary>
    public string? TitleColor { get; init; }

    /// <summary>The button color, in HEX.</summary>
    public string? ButtonColor { get; init; }

    /// <summary>The text color, in HEX.</summary>
    public string? TextColor { get; init; }

    /// <summary>The button image URL, when present.</summary>
    public string? ImageUrl { get; init; }
}

/// <summary>A recap action button with its kind and data.</summary>
public sealed class RecapButton
{
    /// <summary>The button kind.</summary>
    public string? Type { get; init; }

    /// <summary>The button content, when present.</summary>
    public RecapButtonData? Data { get; init; }
}

/// <summary>The payload of a recap content block: its layout, text blocks, images and statistics.</summary>
public sealed class RecapContentData
{
    /// <summary>The vertical alignment of the content.</summary>
    public string? VerticalAlignment { get; init; }

    /// <summary>The content blocks.</summary>
    public IReadOnlyList<RecapBlock>? Blocks { get; init; }

    /// <summary>The content title.</summary>
    public string? Title { get; init; }

    /// <summary>The content subtitle.</summary>
    public string? Subtitle { get; init; }

    /// <summary>The content image, when present.</summary>
    public RecapImage? Image { get; init; }

    /// <summary>The overlay image URL, when present.</summary>
    public string? OverlayImage { get; init; }

    /// <summary>The content header.</summary>
    public string? Header { get; init; }

    /// <summary>The layout of the content, when present.</summary>
    public RecapLayout? Layout { get; init; }

    /// <summary>Whether serial numbers are shown next to the items.</summary>
    public bool? ShowOrder { get; init; }

    /// <summary>The statistics items, when present.</summary>
    public IReadOnlyList<RecapStatsItem>? Items { get; init; }

    /// <summary>The text blocks, when present.</summary>
    public IReadOnlyList<RecapText>? Texts { get; init; }

    /// <summary>The collage images, when present.</summary>
    public IReadOnlyList<RecapCollageImage>? Images { get; init; }
}

/// <summary>A recap content block with its kind, data and disclaimer.</summary>
public sealed class RecapContent
{
    /// <summary>The content kind.</summary>
    public string? Type { get; init; }

    /// <summary>The content payload, when present.</summary>
    public RecapContentData? Data { get; init; }

    /// <summary>The disclaimer shown with the content, when present.</summary>
    public RecapDisclaimer? Disclaimer { get; init; }
}

/// <summary>A state of a recap slide: the background, animations and actions of one step.</summary>
public sealed class RecapState
{
    /// <summary>The state identifier.</summary>
    public string? Id { get; init; }

    /// <summary>The state kind.</summary>
    public string? Type { get; init; }

    /// <summary>How the state advances to the next one.</summary>
    public string? Advance { get; init; }

    /// <summary>The progress percentage shown by the state.</summary>
    public double? ProgressPercent { get; init; }

    /// <summary>Whether the button is hidden in this state.</summary>
    public bool? ButtonHidden { get; init; }

    /// <summary>The animation played on entering the state, when present.</summary>
    public RecapAnimation? Animation { get; init; }

    /// <summary>The video played in the state, when present.</summary>
    public RecapVideo? Video { get; init; }

    /// <summary>The background of the state, when present.</summary>
    public RecapBackground? Background { get; init; }

    /// <summary>The backward entry animation, when present.</summary>
    public RecapBackwardEntry? BackwardEntry { get; init; }

    /// <summary>The user actions allowed during the transition, when present.</summary>
    public RecapUserActions? UserActionsDuringTransition { get; init; }
}

/// <summary>A single slide of a recap: its background, content, button, trailer and states.</summary>
public sealed class RecapSlide
{
    /// <summary>The slide identifier.</summary>
    public string? Id { get; init; }

    /// <summary>The slide background, when present.</summary>
    public RecapBackground? Background { get; init; }

    /// <summary>The promotional logo URL, when present.</summary>
    public string? PromoLogo { get; init; }

    /// <summary>The slide action button, when present.</summary>
    public RecapButton? Button { get; init; }

    /// <summary>The slide content, when present.</summary>
    public RecapContent? Content { get; init; }

    /// <summary>The trailer attached to the slide, when present.</summary>
    public TrailerInfo? Trailer { get; init; }

    /// <summary>Whether the trailer stops when the user enters the slide.</summary>
    public bool? StopTrailerOnEnter { get; init; }

    /// <summary>The slide metadata, when present.</summary>
    public RecapMeta? Meta { get; init; }

    /// <summary>The states of the slide, when present.</summary>
    public IReadOnlyList<RecapState>? States { get; init; }
}

/// <summary>A recap (year-in-review style presentation): logos and the ordered slides.</summary>
public sealed class RecapSlides
{
    /// <summary>The logo URL.</summary>
    public string? Logo { get; init; }

    /// <summary>The logos for each orientation, when present.</summary>
    public RecapLogos? Logos { get; init; }

    /// <summary>Whether the recap is rendered as stories.</summary>
    public bool? IsStories { get; init; }

    /// <summary>The recap slides.</summary>
    public IReadOnlyList<RecapSlide>? Slides { get; init; }
}
