namespace YandexMusic.Ynison;

/// <summary>The state of the client's connection to Ynison.</summary>
public enum ConnectionState
{
    /// <summary>The client is not running.</summary>
    Disconnected = 0,

    /// <summary>The client is connecting or reconnecting.</summary>
    Connecting = 1,

    /// <summary>Connected; another device or no device is playing.</summary>
    Passive = 2,

    /// <summary>Connected and this device is playing sound.</summary>
    Active = 3,
}

/// <summary>How a device joins the Ynison session.</summary>
public enum ConnectionType
{
    /// <summary>A normal device visible in the device list and able to control and be controlled.</summary>
    Standard = 0,

    /// <summary>A private group where the device is always active and does not see other devices.</summary>
    PrivateGroup = 1,

    /// <summary>A spectator remote that is not listed and cannot become active.</summary>
    Spectator = 2,
}

/// <summary>An action a protocol connection can perform.</summary>
public enum Capability
{
    /// <summary>Pause, resume, seek and track switching.</summary>
    Playback = 0,

    /// <summary>Changing the playback speed.</summary>
    PlaybackSpeed = 1,

    /// <summary>Changing the repeat mode.</summary>
    Repeat = 2,

    /// <summary>Enabling and disabling shuffle.</summary>
    Shuffle = 3,

    /// <summary>Adding, removing and moving queue items.</summary>
    EditQueue = 4,

    /// <summary>Starting a prepared queue on the active device.</summary>
    PlayQueue = 5,

    /// <summary>Starting a source that the active device resolves itself.</summary>
    StartSource = 6,

    /// <summary>Changing a device's volume.</summary>
    Volume = 7,

    /// <summary>Transferring playback to another device.</summary>
    Transfer = 8,

    /// <summary>Suppressing events while the device is passive.</summary>
    MuteEvents = 9,

    /// <summary>Joining a private group.</summary>
    PrivateGroup = 10,

    /// <summary>Joining as a spectator.</summary>
    Spectator = 11,
}

/// <summary>The kind of an item in a playback queue.</summary>
public enum ItemType
{
    /// <summary>Not specified or not known to the library.</summary>
    Unspecified = 0,

    /// <summary>A catalogue track.</summary>
    Track = 1,

    /// <summary>A local track from the device.</summary>
    LocalTrack = 2,

    /// <summary>An infinite stream such as generative music or FM radio.</summary>
    Infinite = 3,

    /// <summary>A video clip.</summary>
    VideoClip = 4,
}

/// <summary>The kind of a playback queue.</summary>
public enum QueueType
{
    /// <summary>An empty queue.</summary>
    Empty = 0,

    /// <summary>Tracks from any source, including a wave continued by recommendations.</summary>
    Tracks = 1,

    /// <summary>A generative music stream.</summary>
    Generative = 2,

    /// <summary>An FM radio stream.</summary>
    FmRadio = 3,

    /// <summary>Video clips.</summary>
    VideoClips = 4,

    /// <summary>Local tracks from the device.</summary>
    LocalTracks = 5,

    /// <summary>A queue kind the library does not know; it must be returned to the server unchanged.</summary>
    Unknown = 6,
}

/// <summary>The kind of source a queue or an item came from.</summary>
public enum SourceType
{
    /// <summary>Not specified: a set of tracks without a common entity.</summary>
    Unspecified = 0,

    /// <summary>An album.</summary>
    Album = 1,

    /// <summary>A playlist.</summary>
    Playlist = 2,

    /// <summary>An artist's popular tracks.</summary>
    Artist = 3,

    /// <summary>A wave (recommendation session).</summary>
    Wave = 4,

    /// <summary>Tracks similar to a given track.</summary>
    SimilarTracks = 5,

    /// <summary>A generative music stream.</summary>
    Generative = 6,

    /// <summary>An FM radio stream.</summary>
    FmRadio = 7,

    /// <summary>Video clips.</summary>
    VideoClips = 8,
}

/// <summary>The place in the app a source was opened from.</summary>
public enum SourceContext
{
    /// <summary>Directly from an album, playlist or artist.</summary>
    Default = 0,

    /// <summary>The tracks section of the user's collection.</summary>
    UserTracks = 1,

    /// <summary>Downloaded tracks.</summary>
    DownloadedTracks = 2,

    /// <summary>Search.</summary>
    Search = 3,

    /// <summary>Listening history.</summary>
    MusicHistory = 4,

    /// <summary>Search over the listening history.</summary>
    MusicHistorySearch = 5,

    /// <summary>An artist in the user's collection.</summary>
    ArtistMyCollection = 6,

    /// <summary>An artist familiar from the wave.</summary>
    ArtistFamiliarFromWave = 7,

    /// <summary>The similar tracks block or screen.</summary>
    SimilarTracks = 8,
}
