using System.Text.Json.Serialization;
using YandexMusic.Models.Artists;
using YandexMusic.Models.Concerts;
using YandexMusic.Serialization;

namespace YandexMusic.Models.Informers;

/// <summary>An image shown by a player informer, with an option to tint it to the theme.</summary>
public sealed class PlayerInformerImage
{
    /// <summary>The image URL.</summary>
    public string? Url { get; init; }

    /// <summary>Whether the image may be tinted to match the player theme.</summary>
    public bool? IsTintable { get; init; }
}

/// <summary>The text and image content of a player informer.</summary>
public sealed class PlayerInformerData
{
    /// <summary>The informer text.</summary>
    public string? Text { get; init; }

    /// <summary>The link opened when the informer is tapped.</summary>
    public string? LinkUrl { get; init; }

    /// <summary>The informer image, when present.</summary>
    public PlayerInformerImage? Image { get; init; }
}

/// <summary>The concert card shown by a player informer.</summary>
public sealed class PlayerInformerConcert
{
    /// <summary>The concert the informer advertises.</summary>
    public Concert? Concert { get; init; }
}

/// <summary>The artist donation prompt shown by a player informer.</summary>
public sealed class PlayerInformerDonation
{
    /// <summary>The identifier of the artist the donation goes to.</summary>
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? ArtistId { get; init; }

    /// <summary>The donation page URL.</summary>
    public string? TipUrl { get; init; }

    /// <summary>The donation goal, when one is set.</summary>
    public ArtistDonationGoal? Goal { get; init; }
}

/// <summary>A single informer delivered for a track: text, a concert, a donation prompt or another kind.</summary>
public sealed class PlayerInformer
{
    /// <summary>The informer kind.</summary>
    public string? Type { get; init; }

    /// <summary>The textual informer content, when present.</summary>
    public PlayerInformerData? InformerData { get; init; }

    /// <summary>The concert card content, when present.</summary>
    public PlayerInformerConcert? ConcertData { get; init; }

    /// <summary>The artist donation content, when present.</summary>
    public PlayerInformerDonation? DonationData { get; init; }
}

/// <summary>Analytics metadata attached to a player informer entry.</summary>
public sealed class PlayerInformerAnalytics
{
    /// <summary>The analytics segment of the informer.</summary>
    public string? Segment { get; init; }
}

/// <summary>An informer entry: its position in the batch, the track it belongs to and the informer itself.</summary>
public sealed class PlayerInformerEntry
{
    /// <summary>The zero-based position of the entry in the response batch.</summary>
    public int? IndexInBatch { get; init; }

    /// <summary>The identifier of the artist the informer is requested for.</summary>
    public string? ArtistId { get; init; }

    /// <summary>The informer, when one was found.</summary>
    public PlayerInformer? Informer { get; init; }

    /// <summary>The error text when the informer could not be built for the track.</summary>
    public string? Error { get; init; }

    /// <summary>The analytics payload of the entry, when present.</summary>
    public PlayerInformerAnalytics? AnalyticsPayload { get; init; }
}

/// <summary>A track requested from the player informers endpoint.</summary>
public sealed class PlayerInformerTrack
{
    /// <summary>The track identifier.</summary>
    public string? TrackId { get; init; }

    /// <summary>The identifiers of the track's artists.</summary>
    public IReadOnlyList<string>? ArtistIds { get; init; }

    /// <summary>The album identifier the track belongs to.</summary>
    public string? AlbumId { get; init; }
}

/// <summary>The player informers returned for the requested tracks.</summary>
public sealed class PlayerInformers
{
    /// <summary>The informer entries in the order the server returned them.</summary>
    public IReadOnlyList<PlayerInformerEntry>? Informers { get; init; }
}
