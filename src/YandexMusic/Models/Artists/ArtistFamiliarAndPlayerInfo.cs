using YandexMusic.Models.Albums;
using YandexMusic.Models.Tracks;

namespace YandexMusic.Models.Artists;

/// <summary>
/// The tracks and albums of an artist the listener already knows from a wave and from their
/// collection. The info endpoint fills only the counts.
/// </summary>
public sealed class ArtistFamiliarYou
{
    /// <summary>The familiar tracks suggested by the wave, when present.</summary>
    public ArtistFamiliarWave? Wave { get; init; }

    /// <summary>The familiar tracks and albums from the listener's collection, when present.</summary>
    public ArtistFamiliarCollection? Collection { get; init; }
}

/// <summary>Familiar tracks of an artist taken from the wave recommendations.</summary>
public sealed class ArtistFamiliarWave
{
    /// <summary>The number of familiar tracks, when reported.</summary>
    public int? TrackCount { get; init; }

    /// <summary>The familiar tracks, when requested.</summary>
    public IReadOnlyList<Track>? Tracks { get; init; }
}

/// <summary>Familiar tracks and albums of an artist from the listener's collection.</summary>
public sealed class ArtistFamiliarCollection
{
    /// <summary>The number of familiar tracks, when reported.</summary>
    public int? TrackCount { get; init; }

    /// <summary>The number of familiar albums, when reported.</summary>
    public int? AlbumCount { get; init; }

    /// <summary>The familiar tracks, when requested.</summary>
    public IReadOnlyList<Track>? Tracks { get; init; }

    /// <summary>The familiar albums, when requested.</summary>
    public IReadOnlyList<Album>? Albums { get; init; }
}

/// <summary>The similar-artists block shown on an artist page.</summary>
public sealed class SimilarArtistsBlock
{
    /// <summary>The items of the block, when present.</summary>
    public IReadOnlyList<SimilarArtistItem>? Items { get; init; }
}

/// <summary>A single entry of a <see cref="SimilarArtistsBlock"/>.</summary>
public sealed class SimilarArtistItem
{
    /// <summary>The entry type, when present.</summary>
    public string? Type { get; init; }

    /// <summary>The similar artist payload, when present.</summary>
    public SimilarArtistData? Data { get; init; }
}

/// <summary>The payload of a similar-artist block entry.</summary>
public sealed class SimilarArtistData
{
    /// <summary>The similar artist, when present.</summary>
    public Artist? Artist { get; init; }

    /// <summary>The trailer availability of the artist, when present.</summary>
    public ArtistTrailerStatus? Trailer { get; init; }
}

/// <summary>An artist entry returned for the player when starting playback by artist.</summary>
public sealed class ArtistPlayerInfo
{
    /// <summary>The artist, when present.</summary>
    public Artist? Artist { get; init; }

    /// <summary>The listener statistics of the artist, when present.</summary>
    public Stats? Stats { get; init; }

    /// <summary>The artist description shown in the player, when present.</summary>
    public string? Description { get; init; }

    /// <summary>The donation entry of the artist, when present.</summary>
    public ArtistDonationData? Donation { get; init; }
}

/// <summary>The response of the player-info artist block: the found artists in request order.</summary>
public sealed class ArtistsPlayerInfo
{
    /// <summary>The artist entries, when present.</summary>
    public IReadOnlyList<ArtistPlayerInfo>? Items { get; init; }
}
