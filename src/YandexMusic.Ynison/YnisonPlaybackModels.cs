using System.Text.Json.Serialization;
using YandexMusic.Models.Tracks;

namespace YandexMusic.Ynison;

/// <summary>
/// A version of a state change. It is compared for equality and ordering; the identifier is the
/// protocol's numeric version rendered as text, or empty when no version was assigned.
/// </summary>
/// <param name="Id">The version identifier.</param>
/// <param name="DeviceId">The device that made the change.</param>
/// <param name="TimestampMs">Unix time of the change in milliseconds.</param>
public sealed record StateVersion(string Id = "", string DeviceId = "", long TimestampMs = 0);

/// <summary>Analytics labels attached to a playable, a queue or a source.</summary>
/// <param name="From">The <c>from</c> label for play reporting.</param>
/// <param name="NavigationId">A navigation hash, when present.</param>
/// <param name="PlaybackActionId">An id gluing playback to the screen it started from, when present.</param>
public sealed record Analytics(string From = "", string? NavigationId = null, string? PlaybackActionId = null);

/// <summary>
/// A recommendation session backing a wave queue. The immutable server identifier is in
/// <see cref="SessionId"/>; the seeds and unplayed recommendations travel separately.
/// </summary>
/// <param name="SessionId">The rotor session identifier.</param>
public sealed record WaveSession(string SessionId = "")
{
    /// <summary>The seeds the session was created from.</summary>
    public IReadOnlyList<string> Seeds { get; init; } = [];

    /// <summary>The not-yet-played recommendations that extend the queue.</summary>
    [JsonIgnore]
    public IReadOnlyList<QueueItem> Recommended { get; init; } = [];
}

/// <summary>
/// The source of a playback queue or an item: an album, playlist, artist, wave, similar tracks or a
/// stream. Factory methods build the common catalogue sources.
/// </summary>
public sealed record Source
{
    /// <summary>The kind of the source.</summary>
    public SourceType Type { get; init; } = SourceType.Unspecified;

    /// <summary>The entity identifier; not used for waves.</summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>The original track title for similar tracks.</summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>The playlist filter id when not all playlist tracks are played.</summary>
    public string? FilterId { get; init; }

    /// <summary>The wave seeds.</summary>
    public IReadOnlyList<string> Seeds { get; init; } = [];

    /// <summary>The place in the app the source was opened from.</summary>
    public SourceContext Context { get; init; } = SourceContext.Default;

    /// <summary>Whether the track came from offline recommendations.</summary>
    public bool IsOffline { get; init; }

    /// <summary>Analytics labels for the source.</summary>
    public Analytics Analytics { get; init; } = new();

    /// <summary>Creates a source from an album.</summary>
    /// <param name="albumId">The album identifier.</param>
    /// <returns>The source.</returns>
    public static Source Album(string albumId) => new() { Type = SourceType.Album, Id = albumId };

    /// <summary>Creates a source from a playlist.</summary>
    /// <param name="playlistId">The playlist identifier, as <c>uid:kind</c> or a UUID.</param>
    /// <param name="filterId">The playlist filter id, when needed.</param>
    /// <returns>The source.</returns>
    public static Source Playlist(string playlistId, string? filterId = null)
        => new() { Type = SourceType.Playlist, Id = playlistId, FilterId = filterId };

    /// <summary>Creates a source from an artist's tracks.</summary>
    /// <param name="artistId">The artist identifier.</param>
    /// <returns>The source.</returns>
    public static Source Artist(string artistId) => new() { Type = SourceType.Artist, Id = artistId };

    /// <summary>Creates a source from a wave.</summary>
    /// <param name="seeds">The wave seeds, for example <c>user:onyourwave</c>.</param>
    /// <returns>The source.</returns>
    public static Source Wave(IEnumerable<string> seeds)
        => new() { Type = SourceType.Wave, Seeds = [.. seeds] };

    /// <summary>Creates a source from tracks similar to a given track.</summary>
    /// <param name="trackId">The source track identifier.</param>
    /// <param name="title">The source track title.</param>
    /// <returns>The source.</returns>
    public static Source SimilarTracks(string trackId, string title = "")
        => new() { Type = SourceType.SimilarTracks, Id = trackId, Title = title, Context = SourceContext.SimilarTracks };

    /// <summary>Creates a source from a generative music stream.</summary>
    /// <param name="streamName">The stream name.</param>
    /// <returns>The source.</returns>
    public static Source Generative(string streamName) => new() { Type = SourceType.Generative, Id = streamName };

    /// <summary>Creates a source from a queue of video clips.</summary>
    /// <param name="queueKind">The queue kind, for example <c>default</c>.</param>
    /// <returns>The source.</returns>
    public static Source VideoClips(string queueKind = "default")
        => new() { Type = SourceType.VideoClips, Id = queueKind };

    /// <summary>Creates a source from an FM radio station.</summary>
    /// <param name="streamSlug">The station slug.</param>
    /// <returns>The source.</returns>
    public static Source FmRadio(string streamSlug) => new() { Type = SourceType.FmRadio, Id = streamSlug };

    /// <summary>Returns a copy of the source without seeds or analytics, used as a table key.</summary>
    internal Source Normalize() => this with { Seeds = [], Analytics = new Analytics() };

    /// <summary>The raw protocol v2 source, kept so unknown fields survive a round trip.</summary>
    internal V2TrackSource? RawV2Source { get; init; }
}

/// <summary>One element of a playback queue. A track may occur several times, so its position matters.</summary>
public sealed record QueueItem
{
    /// <summary>The track, clip or stream identifier.</summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>The album identifier of a track, when known.</summary>
    public string? AlbumId { get; init; }

    /// <summary>The kind of the element.</summary>
    public ItemType Type { get; init; } = ItemType.Track;

    /// <summary>The title, or an empty string when the protocol does not send one.</summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>The cover URL, which may contain a size placeholder.</summary>
    public string? CoverUrl { get; init; }

    /// <summary>The recommendation batch identifier for a wave track.</summary>
    public string? BatchId { get; init; }

    /// <summary>The source the element came from.</summary>
    public Source? Source { get; init; }

    /// <summary>Analytics labels for the element.</summary>
    public Analytics Analytics { get; init; } = new();

    /// <summary>The duration in milliseconds when known ahead of time.</summary>
    public long DurationMs { get; init; }

    /// <summary>The raw protocol playable, kept so unknown fields survive a round trip.</summary>
    internal Playable? RawPlayable { get; init; }

    /// <summary>The raw protocol v2 playable, kept so unknown fields survive a round trip.</summary>
    internal object? RawV2Playable { get; init; }

    /// <summary>Creates a queue item from a catalogue track.</summary>
    /// <param name="track">The track.</param>
    /// <param name="source">The source of the track, when known.</param>
    /// <returns>The queue item.</returns>
    public static QueueItem FromTrack(Track track, Source? source = null)
    {
        ArgumentNullException.ThrowIfNull(track);

        var albumId = track.Albums.Count > 0 ? track.Albums[0].Id : null;
        return new QueueItem
        {
            Id = track.Id,
            AlbumId = string.IsNullOrEmpty(albumId) ? null : albumId,
            Type = ItemType.Track,
            Title = track.Title,
            CoverUrl = track.CoverUri,
            Source = source,
            DurationMs = track.DurationMs,
        };
    }

    /// <summary>Returns this item with <paramref name="source"/> when it has no source of its own.</summary>
    /// <param name="source">The default source.</param>
    /// <returns>The item carrying a source.</returns>
    public QueueItem WithSource(Source? source)
        => source is null || Source is not null ? this : this with { Source = source };

    /// <summary>Whether two items describe the same playable, even if the title arrived later.</summary>
    /// <param name="other">The other item.</param>
    /// <returns><see langword="true"/> when the kind, identifier and album match.</returns>
    internal bool SameItem(QueueItem? other)
        => other is not null && Type == other.Type
            && string.Equals(Id, other.Id, StringComparison.Ordinal)
            && string.Equals(AlbumId, other.AlbumId, StringComparison.Ordinal);
}

/// <summary>
/// A playback queue. Indices always refer to <see cref="Items"/> in their original order; the
/// shuffle order is kept separately. Queues are immutable values.
/// </summary>
public sealed record Queue
{
    /// <summary>The kind of the queue.</summary>
    public QueueType Type { get; init; } = QueueType.Empty;

    /// <summary>The elements in their original order.</summary>
    public IReadOnlyList<QueueItem> Items { get; init; } = [];

    /// <summary>The index of the current element, or <c>-1</c> for an empty queue.</summary>
    public int CurrentIndex { get; init; } = -1;

    /// <summary>The last reached element index when the wave continues the queue, otherwise the size.</summary>
    public int LiveIndex { get; init; } = -1;

    /// <summary>The repeat mode.</summary>
    public RepeatMode RepeatMode { get; init; } = RepeatMode.None;

    /// <summary>The playback order (a permutation of item indices), or <see langword="null"/> when shuffle is off.</summary>
    public IReadOnlyList<int>? Shuffle { get; init; }

    /// <summary>The queue identifier for generative, FM radio or video clip queues.</summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>The entity the queue was started from.</summary>
    public Source? Source { get; init; }

    /// <summary>The recommendation session that continues the queue, when present.</summary>
    public WaveSession? Wave { get; init; }

    /// <summary>Analytics labels for the queue.</summary>
    public Analytics Analytics { get; init; } = new();

    /// <summary>The version of the last queue change.</summary>
    public StateVersion Version { get; init; } = new();

    /// <summary>A number that changes when another device replaces or edits the queue.</summary>
    public long Generation { get; init; }

    /// <summary>Whether a start fell back to another track because the requested one was unavailable.</summary>
    public bool IsStartReplaced { get; init; }

    /// <summary>The raw protocol queue, kept so unknown fields survive a round trip.</summary>
    internal PlayerQueue? RawQueue { get; init; }

    /// <summary>The raw protocol v2 queue, kept so unknown fields survive a round trip.</summary>
    internal V2PlayerQueue? RawV2Queue { get; init; }

    /// <summary>The current element, or <see langword="null"/> for an empty queue.</summary>
    public QueueItem? CurrentItem
        => CurrentIndex >= 0 && CurrentIndex < Items.Count ? Items[CurrentIndex] : null;

    /// <summary>Whether shuffle is enabled.</summary>
    public bool IsShuffled => Shuffle is { Count: > 0 };

    /// <summary>Creates a queue of tracks with validation of the starting index.</summary>
    /// <param name="items">The items in the original order.</param>
    /// <param name="source">The source of the queue, assigned to items without their own.</param>
    /// <param name="currentIndex">The index of the first played item.</param>
    /// <param name="repeatMode">The repeat mode.</param>
    /// <param name="wave">The recommendation session continuing the queue.</param>
    /// <returns>The queue.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="currentIndex"/> is outside the items.</exception>
    public static Queue FromItems(
        IEnumerable<QueueItem> items,
        Source? source = null,
        int currentIndex = 0,
        RepeatMode repeatMode = RepeatMode.None,
        WaveSession? wave = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        var list = items as IReadOnlyList<QueueItem> ?? items.ToList();
        if (list.Count == 0 || currentIndex < 0 || currentIndex >= list.Count)
        {
            throw new ArgumentOutOfRangeException(
                nameof(currentIndex),
                currentIndex,
                $"Index {currentIndex} is outside a queue of {list.Count} items.");
        }

        return new Queue
        {
            Type = QueueType.Tracks,
            Items = [.. list.Select(item => item.WithSource(source))],
            CurrentIndex = currentIndex,
            LiveIndex = wave is not null ? currentIndex : list.Count,
            RepeatMode = repeatMode,
            Source = source,
            Wave = wave,
        };
    }

    /// <summary>Creates the empty queue of the given kind.</summary>
    internal static Queue Empty(QueueType type = QueueType.Empty) => new() { Type = type };
}

/// <summary>The playback status of a queue.</summary>
public sealed record PlaybackStatus
{
    /// <summary>The position in milliseconds at <see cref="TimestampMs"/>.</summary>
    public long PositionMs { get; init; }

    /// <summary>The item duration in milliseconds, or <c>0</c> when unknown.</summary>
    public long DurationMs { get; init; }

    /// <summary>Whether playback is paused.</summary>
    public bool Paused { get; init; } = true;

    /// <summary>The playback speed multiplier.</summary>
    public double Speed { get; init; } = 1.0;

    /// <summary>Unix time in milliseconds the position refers to.</summary>
    public long TimestampMs { get; init; }

    /// <summary>The version of the last status change.</summary>
    public StateVersion Version { get; init; } = new();

    /// <summary>Returns the position extrapolated to <paramref name="nowMs"/>, clamped to the duration.</summary>
    /// <param name="nowMs">Unix time in milliseconds; defaults to the current clock.</param>
    /// <returns>The current position in milliseconds.</returns>
    public long GetPositionMs(long? nowMs = null)
    {
        var position = PositionMs;
        if (!Paused && TimestampMs > 0)
        {
            var now = nowMs ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var elapsed = Math.Max(0, now - TimestampMs);
            position += (long)(elapsed * (Speed > 0 ? Speed : 1.0));
        }

        if (DurationMs > 0)
        {
            position = Math.Min(position, DurationMs);
        }

        return Math.Max(0, position);
    }

    /// <summary>The raw protocol status, kept for round-tripping unknown fields.</summary>
    internal PlayingStatus? RawStatus { get; init; }

    /// <summary>The raw protocol v2 status, kept for round-tripping unknown fields.</summary>
    internal V2PlayingStatus? RawV2Status { get; init; }
}

/// <summary>A device participating in the Ynison session.</summary>
public sealed record PlaybackDevice
{
    /// <summary>The device identifier.</summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>The device title shown to other clients.</summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>The device type.</summary>
    public DeviceType Type { get; init; } = DeviceType.Unspecified;

    /// <summary>The client application name.</summary>
    public string AppName { get; init; } = string.Empty;

    /// <summary>The client application version.</summary>
    public string AppVersion { get; init; } = string.Empty;

    /// <summary>Whether the device can be active and play sound.</summary>
    public bool CanBePlayer { get; init; }

    /// <summary>Whether the device can control other devices.</summary>
    public bool CanBeRemoteController { get; init; }

    /// <summary>Whether the device's volume can be changed from another device.</summary>
    public bool CanBeVolumeControlled { get; init; }

    /// <summary>The device volume in [0.0; 1.0].</summary>
    public double Volume { get; init; }

    /// <summary>Whether the device is currently disconnected from Ynison.</summary>
    public bool IsOffline { get; init; }

    /// <summary>The version of the last volume change.</summary>
    public StateVersion VolumeVersion { get; init; } = new();
}

/// <summary>A snapshot of the session's playback and devices, independent of the protocol version.</summary>
public sealed record PlaybackState
{
    /// <summary>The playback queue.</summary>
    public Queue Queue { get; init; } = new();

    /// <summary>The playback status.</summary>
    public PlaybackStatus Status { get; init; } = new();

    /// <summary>All devices of the session, including offline ones.</summary>
    public IReadOnlyList<PlaybackDevice> Devices { get; init; } = [];

    /// <summary>The active (sound-playing) device identifier, or <see langword="null"/> when none is active.</summary>
    public string? ActiveDeviceId { get; init; }

    /// <summary>The raw protocol frame this snapshot was built from, when any.</summary>
    internal PutYnisonStateResponse? RawResponse { get; init; }

    /// <summary>The raw protocol v2 player state this snapshot was built from, when any.</summary>
    internal V2PlayerState? RawV2State { get; init; }

    /// <summary>The item currently selected in the queue, or <see langword="null"/>.</summary>
    public QueueItem? CurrentItem => Queue.CurrentItem;

    /// <summary>The active device, or <see langword="null"/> when none is active or it is not listed.</summary>
    public PlaybackDevice? ActiveDevice
        => string.IsNullOrEmpty(ActiveDeviceId)
            ? null
            : Devices.FirstOrDefault(device => string.Equals(device.Id, ActiveDeviceId, StringComparison.Ordinal));

    /// <summary>Finds a device of the session by its identifier.</summary>
    /// <param name="deviceId">The device identifier.</param>
    /// <returns>The device, or <see langword="null"/> when it is not in the list.</returns>
    public PlaybackDevice? GetDevice(string deviceId)
        => Devices.FirstOrDefault(device => string.Equals(device.Id, deviceId, StringComparison.Ordinal));
}

/// <summary>Options for starting a queue from a source.</summary>
public sealed record StartOptions
{
    /// <summary>The index of the starting item in the source, or random when <see langword="null"/> with shuffle.</summary>
    public int? Index { get; init; }

    /// <summary>The start position in milliseconds.</summary>
    public long PositionMs { get; init; }

    /// <summary>The repeat mode for the started queue.</summary>
    public RepeatMode RepeatMode { get; init; } = RepeatMode.None;

    /// <summary>Whether to shuffle the started queue.</summary>
    public bool Shuffle { get; init; }

    /// <summary>Already known items preceding the recommendations of a wave.</summary>
    public IReadOnlyList<QueueItem> Items { get; init; } = [];

    /// <summary>Already known recommendations of a wave.</summary>
    public IReadOnlyList<QueueItem> Recommended { get; init; } = [];

    /// <summary>The last reached item index of a wave queue, when known.</summary>
    public int? LiveIndex { get; init; }

    /// <summary>Whether a wave should start from its first recommendation.</summary>
    public bool FromRecommendation { get; init; }
}
