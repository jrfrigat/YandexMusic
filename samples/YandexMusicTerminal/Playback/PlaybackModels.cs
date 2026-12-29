namespace YandexMusicTerminal.Playback;

/// <summary>The state of an <see cref="IAudioPlayer"/>.</summary>
public enum PlaybackState
{
    /// <summary>Nothing is loaded.</summary>
    Idle,

    /// <summary>A track is being loaded/buffered.</summary>
    Buffering,

    /// <summary>Audio is playing.</summary>
    Playing,

    /// <summary>Playback is paused.</summary>
    Paused,

    /// <summary>Playback was stopped by the user.</summary>
    Stopped,

    /// <summary>The current track finished on its own.</summary>
    Ended,

    /// <summary>Loading or playback failed.</summary>
    Error,
}

/// <summary>How the queue repeats when playback reaches the last track.</summary>
public enum QueueRepeatMode
{
    /// <summary>Play through the queue once and stop.</summary>
    None,

    /// <summary>Wrap from the last track back to the first.</summary>
    All,

    /// <summary>Replay the current track when it ends.</summary>
    One,
}

/// <summary>
/// Where a playback queue came from. It travels with every <see cref="PlaybackItem"/> so the
/// play-reporting and radio feedback can tell the API what the user is listening to, and radio
/// queues know which session to fetch the next batch from.
/// </summary>
/// <param name="From">The analytics "from" label (for example "search", "album", "mywave").</param>
/// <param name="AlbumId">The album the queue was built from, when applicable.</param>
/// <param name="PlaylistId">The playlist the queue was built from, when applicable.</param>
/// <param name="Station">The seed the radio was started from, when the queue is a radio batch.</param>
/// <param name="BatchId">The radio batch the item arrived in; refreshed on every continuation.</param>
/// <param name="RadioSessionId">The radio session feedback for the item goes to.</param>
/// <param name="RadioKey">The handle the next radio batch is fetched with.</param>
/// <param name="Context">The play-report context (album, artist, playlist, radio, various), when known.</param>
/// <param name="ContextItem">The identifier of the play-report context item, when known.</param>
public sealed record PlaybackOrigin(
    string From,
    string? AlbumId = null,
    string? PlaylistId = null,
    string? Station = null,
    string? BatchId = null,
    string? RadioSessionId = null,
    string? RadioKey = null,
    string? Context = null,
    string? ContextItem = null);

/// <summary>
/// A single thing to play. The audio URL is resolved lazily so the queue can hold tracks long before
/// (and without ever) fetching a stream — useful when there is no subscription/token.
/// </summary>
/// <param name="Id">The track identifier.</param>
/// <param name="Title">The track title.</param>
/// <param name="Artist">The display artist(s).</param>
/// <param name="Duration">The known track duration.</param>
/// <param name="ResolveStreamUrlAsync">Resolves a direct media URL, or <see langword="null"/> when unavailable.</param>
/// <param name="Origin">Where the track's queue came from, for play reporting.</param>
/// <param name="ResolveFallbackStreamUrlAsync">
/// Resolves a plainer stream (standard MP3) to try when the player cannot open the first one, for
/// example a lossless file in a codec the platform does not decode; <see langword="null"/> for none.
/// </param>
public sealed record PlaybackItem(
    string Id,
    string Title,
    string Artist,
    TimeSpan Duration,
    Func<CancellationToken, Task<string?>> ResolveStreamUrlAsync,
    PlaybackOrigin? Origin = null,
    Func<CancellationToken, Task<string?>>? ResolveFallbackStreamUrlAsync = null);
