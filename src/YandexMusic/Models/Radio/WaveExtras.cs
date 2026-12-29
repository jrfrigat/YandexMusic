using YandexMusic.Models.WaveRooms;

namespace YandexMusic.Models.Radio;

/// <summary>A page of the user's wave collection: liked waves and shared rooms.</summary>
public sealed class CollectionWaves
{
    /// <summary>The items on this page.</summary>
    public IReadOnlyList<CollectionWaveItem>? Content { get; init; }

    /// <summary>The token that opens the next page, when one exists.</summary>
    public string? NextPageToken { get; init; }
}

/// <summary>One entry of the wave collection: its kind and the wave, agent or room it points to.</summary>
public sealed class CollectionWaveItem
{
    /// <summary>The entry kind reported by the server.</summary>
    public string? Type { get; init; }

    /// <summary>The entry payload, when present.</summary>
    public CollectionWaveData? Data { get; init; }
}

/// <summary>The payload of a collection wave entry: a wave, its agent or the room it belongs to.</summary>
public sealed class CollectionWaveData
{
    /// <summary>The wave itself, when present.</summary>
    public Wave? Wave { get; init; }

    /// <summary>The visual agent presenting the wave, when present.</summary>
    public WaveAgent? Agent { get; init; }

    /// <summary>The room the wave belongs to, when the entry is a room.</summary>
    public WaveRoom? Room { get; init; }
}

/// <summary>The result of looking up several waves by their seed lists.</summary>
public sealed class WaveBatch
{
    /// <summary>The waves that were found.</summary>
    public IReadOnlyList<WaveBatchItem>? Waves { get; init; }

    /// <summary>The waves that could not be resolved, with the reason.</summary>
    public IReadOnlyList<WaveBatchError>? Errors { get; init; }
}

/// <summary>A wave returned by the batch lookup together with the identifier it was requested by.</summary>
public sealed class WaveBatchItem
{
    /// <summary>The seed lists identifying the wave.</summary>
    public WaveId? WaveId { get; init; }

    /// <summary>The resolved wave data, when found.</summary>
    public SimilarEntityData? Wave { get; init; }
}

/// <summary>A wave the batch lookup could not resolve.</summary>
public sealed class WaveBatchError
{
    /// <summary>The seed lists identifying the requested wave.</summary>
    public WaveId? WaveId { get; init; }

    /// <summary>The error text returned by the server.</summary>
    public string? Error { get; init; }
}

/// <summary>The identifier of a shared wave link.</summary>
public sealed class WaveShareLink
{
    /// <summary>The share identifier that can be exchanged for the wave.</summary>
    public string? ShareId { get; init; }
}

/// <summary>The wave behind a shared link.</summary>
public sealed class WaveShare
{
    /// <summary>The shared wave data, when available.</summary>
    public SimilarEntityData? Data { get; init; }
}

/// <summary>Animation and background assets used to present the wave.</summary>
public sealed class WaveAnimations
{
    /// <summary>The animation of the wave collection screen.</summary>
    public string? CollectionAnimation { get; init; }

    /// <summary>The animation of the personal playlists screen.</summary>
    public string? PersonalPlaylistsAnimation { get; init; }

    /// <summary>The background image URL of the personal collection.</summary>
    public string? PersonalBackgroundImageUrl { get; init; }

    /// <summary>The square animation of the wave agent.</summary>
    public string? SquareAgentAnimation { get; init; }

    /// <summary>The circular animation of the wave agent.</summary>
    public string? CircleAgentAnimation { get; init; }
}

/// <summary>The "start wave from your collection" button with its labels, seeds and styling.</summary>
public sealed class WaveButton
{
    /// <summary>The button title.</summary>
    public string? Title { get; init; }

    /// <summary>The button headline.</summary>
    public string? Header { get; init; }

    /// <summary>The animation URL shown with the button.</summary>
    public string? AnimationUrl { get; init; }

    /// <summary>The background image URL of the button block.</summary>
    public string? BackgroundImageUrl { get; init; }

    /// <summary>The station identifier the button starts, when provided.</summary>
    public string? StationId { get; init; }

    /// <summary>The seeds the button starts the wave with.</summary>
    public IReadOnlyList<string>? Seeds { get; init; }

    /// <summary>The colours of the button block.</summary>
    public WaveColors? Colors { get; init; }

    /// <summary>The visual agent shown with the button, when present.</summary>
    public WaveAgent? Agent { get; init; }
}

/// <summary>The colour palette of a wave or of its button.</summary>
public sealed class WaveColors
{
    /// <summary>The average colour of the wave artwork.</summary>
    public string? Average { get; init; }

    /// <summary>The colour used for the wave text.</summary>
    public string? WaveText { get; init; }
}

/// <summary>The seed lists identifying a wave.</summary>
public sealed class WaveId
{
    /// <summary>The seeds of the wave.</summary>
    public IReadOnlyList<string>? Seeds { get; init; }
}
