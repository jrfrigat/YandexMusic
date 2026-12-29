using YandexMusic.Models;
using YandexMusic.Models.Albums;
using YandexMusic.Models.Artists;

namespace YandexMusic.Models.Wheel;

/// <summary>The position from which playback of a wheel item should resume.</summary>
public sealed class WheelResumeFrom
{
    /// <summary>The track identifier to resume.</summary>
    public string? TrackId { get; init; }

    /// <summary>The playback position within the track, in seconds.</summary>
    public double? StartPositionSec { get; init; }
}

/// <summary>The payload of a wheel item: a wave, an album, a resumed track or a promotion.</summary>
public sealed class WheelItemData
{
    /// <summary>The promotion identifier.</summary>
    public string? Id { get; init; }

    /// <summary>The item title.</summary>
    public string? Title { get; init; }

    /// <summary>The item description.</summary>
    public string? Description { get; init; }

    /// <summary>The wave the item represents, when present.</summary>
    public Wave? Wave { get; init; }

    /// <summary>The wave agent (mascot) of the item, when present.</summary>
    public WaveAgent? Agent { get; init; }

    /// <summary>The album the item represents, when present.</summary>
    public Album? Album { get; init; }

    /// <summary>The album artists, when present.</summary>
    public IReadOnlyList<Artist>? Artists { get; init; }

    /// <summary>The place to resume playback from, when present.</summary>
    public WheelResumeFrom? ResumeFrom { get; init; }

    /// <summary>The action triggered when the item is tapped, when present.</summary>
    public SkeletonViewAllAction? Action { get; init; }

    /// <summary>The item cover, when present.</summary>
    public Cover? Cover { get; init; }

    /// <summary>The item accent color, in HEX.</summary>
    public string? Color { get; init; }
}

/// <summary>An item of the wheel: its kind, display style, description and payload.</summary>
public sealed class WheelItem
{
    /// <summary>The item identifier.</summary>
    public string? Id { get; init; }

    /// <summary>The item kind.</summary>
    public string? Type { get; init; }

    /// <summary>How the item is displayed.</summary>
    public string? Style { get; init; }

    /// <summary>The item description.</summary>
    public string? Description { get; init; }

    /// <summary>The item payload, when present.</summary>
    public WheelItemData? Data { get; init; }
}

/// <summary>The wheel returned by the wheel endpoint: its identifier and items.</summary>
public sealed class Wheel
{
    /// <summary>The wheel identifier used in feedback events.</summary>
    public string? WheelId { get; init; }

    /// <summary>The items of the wheel.</summary>
    public IReadOnlyList<WheelItem>? Items { get; init; }
}

/// <summary>The context a wheel is requested for: an album, an artist, a playlist or wave seeds.</summary>
public sealed class WheelContextData
{
    /// <summary>The album or artist identifier, when the context is an entity.</summary>
    public string? Id { get; init; }

    /// <summary>The playlist UUID, when the context is a playlist.</summary>
    public string? PlaylistUuid { get; init; }

    /// <summary>The wave seeds, when the context is a wave.</summary>
    public IReadOnlyList<string>? Seeds { get; init; }
}

/// <summary>The context a wheel is requested for: its kind and optional data.</summary>
public sealed class WheelContext
{
    /// <summary>The context kind; the client defaults to <c>EMPTY</c>.</summary>
    public string? Type { get; init; }

    /// <summary>The context data, when the kind needs one.</summary>
    public WheelContextData? Data { get; init; }
}

/// <summary>The item a wheel feedback event refers to.</summary>
public sealed class WheelFeedbackItem
{
    /// <summary>The item kind.</summary>
    public string? Type { get; init; }

    /// <summary>The item identifier.</summary>
    public string? Id { get; init; }
}

/// <summary>A wheel feedback event: what happened to which item and when.</summary>
public sealed class WheelFeedback
{
    /// <summary>The wheel identifier the event belongs to.</summary>
    public string? WheelId { get; init; }

    /// <summary>The event time in Unix milliseconds.</summary>
    public long? Timestamp { get; init; }

    /// <summary>The event kind.</summary>
    public string? EventType { get; init; }

    /// <summary>The item the event refers to, when present.</summary>
    public WheelFeedbackItem? Item { get; init; }

    /// <summary>The position of the item in the wheel.</summary>
    public int? Position { get; init; }
}
