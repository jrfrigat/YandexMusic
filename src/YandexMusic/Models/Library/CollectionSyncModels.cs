using System.Text.Json.Serialization;
using YandexMusic.Serialization;

namespace YandexMusic.Models.Library;

/// <summary>The collection section requested from the collection sync endpoint.</summary>
public enum CollectionSyncType
{
    /// <summary>Tracks with a like mark.</summary>
    LikedTracks,

    /// <summary>Albums with a like mark.</summary>
    LikedAlbums,

    /// <summary>Artists with a like mark.</summary>
    LikedArtists,

    /// <summary>Clips with a like mark.</summary>
    LikedClips,

    /// <summary>Waves with a like mark.</summary>
    LikedWaves,

    /// <summary>Liked playlists.</summary>
    LikedPlaylists,

    /// <summary>The user's own playlists.</summary>
    OwnPlaylists,

    /// <summary>Pre-saved albums.</summary>
    PresavedAlbums,
}

/// <summary>The response of the collection sync endpoint: the changed sections of the collection.</summary>
public sealed class CollectionSync
{
    /// <summary>The collection sections, when present.</summary>
    public CollectionSyncSections? Values { get; init; }
}

/// <summary>All collection sections returned by a sync request. Sections whose revision was current are absent.</summary>
public sealed class CollectionSyncSections
{
    /// <summary>The liked tracks section.</summary>
    public CollectionSyncSection? LikedTracks { get; init; }

    /// <summary>The liked albums section.</summary>
    public CollectionSyncSection? LikedAlbums { get; init; }

    /// <summary>The liked artists section.</summary>
    public CollectionSyncSection? LikedArtists { get; init; }

    /// <summary>The liked clips section.</summary>
    public CollectionSyncSection? LikedClips { get; init; }

    /// <summary>The liked waves section.</summary>
    public CollectionSyncSection? LikedWaves { get; init; }

    /// <summary>The liked playlists section.</summary>
    public CollectionSyncPlaylists? LikedPlaylists { get; init; }

    /// <summary>The user's own playlists section.</summary>
    public CollectionSyncPlaylists? OwnPlaylists { get; init; }

    /// <summary>The pre-saved albums section.</summary>
    public CollectionSyncPresaves? PresavedAlbums { get; init; }
}

/// <summary>A collection section with revision info, values and an optional error.</summary>
public sealed class CollectionSyncSection
{
    /// <summary>The revision and checksum of the section, when present.</summary>
    public CollectionSyncInfo? Info { get; init; }

    /// <summary>The liked and disliked items of the section, when present.</summary>
    public CollectionSyncValues? Values { get; init; }

    /// <summary>The error of the section, when the server reported one.</summary>
    public CollectionSyncError? Error { get; init; }
}

/// <summary>The revision and checksum of a collection section.</summary>
public sealed class CollectionSyncInfo
{
    /// <summary>The revision number of the section.</summary>
    public int? Revision { get; init; }

    /// <summary>The snapshot number of the section.</summary>
    public int? Snapshot { get; init; }

    /// <summary>The checksum of the section, when present.</summary>
    public CollectionSyncChecksum? Checksum { get; init; }
}

/// <summary>The checksum wrapper of a collection section (currently carries no fields).</summary>
public sealed class CollectionSyncChecksum
{
}

/// <summary>An error attached to one collection sync section.</summary>
public sealed class CollectionSyncError
{
    /// <summary>The error code.</summary>
    public string? Code { get; init; }
}

/// <summary>The liked and disliked items of a collection section.</summary>
public sealed class CollectionSyncValues
{
    /// <summary>The liked items.</summary>
    public IReadOnlyList<CollectionSyncItem>? Liked { get; init; }

    /// <summary>The disliked items.</summary>
    public IReadOnlyList<CollectionSyncItem>? Disliked { get; init; }
}

/// <summary>One item of a collection section: a track, album, artist, clip or wave.</summary>
public sealed class CollectionSyncItem
{
    /// <summary>The track identifier, when the item is a track.</summary>
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? TrackId { get; init; }

    /// <summary>The album identifier, when the item is an album or a track with an album.</summary>
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? AlbumId { get; init; }

    /// <summary>The artist identifier, when the item is an artist.</summary>
    public long? ArtistId { get; init; }

    /// <summary>The clip identifier, when the item is a clip.</summary>
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? ClipId { get; init; }

    /// <summary>The wave seeds, when the item is a wave.</summary>
    public IReadOnlyList<string>? Seeds { get; init; }

    /// <summary>The time the mark was changed in ISO 8601 form, when present.</summary>
    public string? Timestamp { get; init; }
}

/// <summary>The playlists sections of a collection sync response.</summary>
public sealed class CollectionSyncPlaylists
{
    /// <summary>The playlist values, when present.</summary>
    public CollectionSyncPlaylistsValues? Values { get; init; }

    /// <summary>The error of the section, when the server reported one.</summary>
    public CollectionSyncError? Error { get; init; }
}

/// <summary>The liked and own playlist lists of a collection sync response.</summary>
public sealed class CollectionSyncPlaylistsValues
{
    /// <summary>The liked playlists.</summary>
    public IReadOnlyList<CollectionSyncPlaylist>? Liked { get; init; }

    /// <summary>The user's own playlists.</summary>
    public IReadOnlyList<CollectionSyncPlaylist>? Playlists { get; init; }
}

/// <summary>A playlist in a collection sync response: its identity, revision and tracks.</summary>
public sealed class CollectionSyncPlaylist
{
    /// <summary>The composite playlist identifier, when present.</summary>
    public CollectionSyncPlaylistId? CompositeData { get; init; }

    /// <summary>The revision info of the playlist, when present.</summary>
    public CollectionSyncInfo? Info { get; init; }

    /// <summary>The track references of the playlist, when included.</summary>
    public IReadOnlyList<CollectionSyncItem>? Values { get; init; }
}

/// <summary>The identity of a playlist in a collection sync response.</summary>
public sealed class CollectionSyncPlaylistId
{
    /// <summary>The owner's user identifier.</summary>
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Uid { get; init; }

    /// <summary>The playlist kind, unique per owner.</summary>
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Kind { get; init; }

    /// <summary>The time the playlist was changed in ISO 8601 form, when present.</summary>
    public string? Timestamp { get; init; }
}

/// <summary>A playlist's known state sent to the collection sync endpoint.</summary>
public sealed class CollectionSyncPlaylistRevision
{
    /// <summary>The owner's user identifier.</summary>
    public string Uid { get; init; } = string.Empty;

    /// <summary>The playlist kind, unique per owner.</summary>
    public string Kind { get; init; } = string.Empty;

    /// <summary>The known playlist revision, when known.</summary>
    public int? Revision { get; init; }

    /// <summary>The known playlist content snapshot, when known.</summary>
    public int? Snapshot { get; init; }

    /// <summary>Whether to return the tracks even when the revision is current (own playlists only).</summary>
    public bool? AllValuesRequired { get; init; }
}

/// <summary>The pre-saved albums section of a collection sync response.</summary>
public sealed class CollectionSyncPresaves
{
    /// <summary>The pre-saves values, when present.</summary>
    public CollectionSyncPresavesValues? Values { get; init; }

    /// <summary>The error of the section, when the server reported one.</summary>
    public CollectionSyncError? Error { get; init; }
}

/// <summary>The pre-saved albums of a collection sync response.</summary>
public sealed class CollectionSyncPresavesValues
{
    /// <summary>The pre-saved albums.</summary>
    public IReadOnlyList<UpcomingAlbum>? PresavedAlbums { get; init; }
}
