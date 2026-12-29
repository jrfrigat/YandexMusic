using YandexMusic.Models;
using YandexMusic.Models.Tracks;

namespace YandexMusic.Endpoints;

/// <summary>Endpoints for retrieving tracks from the catalogue.</summary>
public interface ITracksClient
{
    /// <summary>Gets a single track by its identifier.</summary>
    /// <param name="trackId">The track identifier (for example <c>"4"</c>).</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The track, or <see langword="null"/> if it does not exist.</returns>
    Task<Track?> GetAsync(string trackId, CancellationToken cancellationToken = default);

    /// <summary>Gets several tracks by their identifiers in a single request.</summary>
    /// <param name="trackIds">The track identifiers.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The tracks that were found, in the order the API returns them.</returns>
    Task<IReadOnlyList<Track>> GetManyAsync(IEnumerable<string> trackIds, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the available download/stream variants for a track. Requires an authenticated session
    /// with the appropriate subscription.
    /// </summary>
    /// <param name="trackId">The track identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The available variants (codecs and bitrates).</returns>
    Task<IReadOnlyList<DownloadInfo>> GetDownloadInfoAsync(string trackId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Resolves a direct MP3 URL for a track, preferring the modern file-info endpoint
    /// (<c>hq</c> quality, MP3 only) and falling back to the legacy download-info granule when the
    /// file-info endpoint is unavailable. The legacy endpoint returns a short silent stub instead
    /// of the track for some accounts, so the file-info path is tried first whenever a token is
    /// available. Requires an authenticated session with the appropriate subscription.
    /// </summary>
    /// <param name="trackId">The track identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The direct media URL, or <see langword="null"/> if no downloadable variant exists.</returns>
    Task<string?> GetDirectLinkAsync(string trackId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the download location of one rendition of a track, including lossless ones. Requires
    /// authentication; <c>lossless</c> also requires a subscription. The server picks the codec from
    /// <paramref name="codecs"/>, preferring <paramref name="quality"/>, and falls back to the best
    /// rendition available when the requested quality is not.
    /// </summary>
    /// <param name="trackId">The track identifier.</param>
    /// <param name="quality">The preferred quality. Known values: <c>lossless</c>, <c>hq</c>, <c>nq</c>.</param>
    /// <param name="codecs">The acceptable codecs. Defaults to every known codec.</param>
    /// <param name="transport">The delivery: <c>raw</c> (plain) or <c>encraw</c> (encrypted, decrypted by <see cref="DownloadAsync"/>).</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The file information, or <see langword="null"/> when the API returns none.</returns>
    Task<TrackFileInfo?> GetFileInfoAsync(
        string trackId,
        string quality = "lossless",
        IEnumerable<string>? codecs = null,
        string transport = "raw",
        CancellationToken cancellationToken = default);

    /// <summary>Gets the file information of several tracks in one request.</summary>
    /// <param name="trackIds">The track identifiers.</param>
    /// <param name="quality">The preferred quality. Known values: <c>lossless</c>, <c>hq</c>, <c>nq</c>.</param>
    /// <param name="codecs">The acceptable codecs. Defaults to every known codec.</param>
    /// <param name="transport">The delivery: <c>raw</c> (plain) or <c>encraw</c> (encrypted).</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The batch result with the <c>downloadInfos</c> list populated, or <see langword="null"/> when unavailable.</returns>
    Task<FileInfoBatch?> GetFileInfoBatchAsync(
        IEnumerable<string> trackIds,
        string quality = "lossless",
        IEnumerable<string>? codecs = null,
        string transport = "raw",
        CancellationToken cancellationToken = default);

    /// <summary>Gets the file information of a track through the second version of the route.</summary>
    /// <param name="trackId">The track identifier.</param>
    /// <param name="quality">The preferred quality. Known values: <c>lossless</c>, <c>hq</c>, <c>nq</c>.</param>
    /// <param name="codecs">The acceptable codecs. Defaults to every known codec.</param>
    /// <param name="transport">The delivery: <c>raw</c> (plain) or <c>encraw</c> (encrypted).</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The rendition, or <see langword="null"/> when the API returns none.</returns>
    Task<TrackFileDownloadInfo?> GetFileInfoV2Async(
        string trackId,
        string quality = "lossless",
        IEnumerable<string>? codecs = null,
        string transport = "raw",
        CancellationToken cancellationToken = default);

    /// <summary>Gets the file information of several tracks through the second version of the route.</summary>
    /// <param name="trackIds">The track identifiers.</param>
    /// <param name="quality">The preferred quality. Known values: <c>lossless</c>, <c>hq</c>, <c>nq</c>.</param>
    /// <param name="codecs">The acceptable codecs. Defaults to every known codec.</param>
    /// <param name="transport">The delivery: <c>raw</c> (plain) or <c>encraw</c> (encrypted).</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The batch result with the <c>fileInfos</c> list populated, or <see langword="null"/> when unavailable.</returns>
    Task<FileInfoBatch?> GetFileInfoV2BatchAsync(
        IEnumerable<string> trackIds,
        string quality = "lossless",
        IEnumerable<string>? codecs = null,
        string transport = "raw",
        CancellationToken cancellationToken = default);

    /// <summary>Checks which of the requested tracks are available.</summary>
    /// <param name="trackIds">The track identifiers to check.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The availability of each track, or <see langword="null"/> when unavailable.</returns>
    Task<TracksAvailability?> GetAvailabilityAsync(IEnumerable<string> trackIds, CancellationToken cancellationToken = default);

    /// <summary>Reconciles known track availability with the server by sending the client's view.</summary>
    /// <param name="tracks">The tracks and their known availability.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The updated availability, or <see langword="null"/> when unavailable.</returns>
    Task<TracksAvailability?> SyncAvailabilityAsync(IReadOnlyList<TrackAvailability> tracks, CancellationToken cancellationToken = default);

    /// <summary>Sends listening events; the modern replacement for <see cref="PlayAudioAsync"/>.</summary>
    /// <param name="plays">The listening events to send.</param>
    /// <param name="clientNow">The client time used for events without a timestamp. Defaults to the current time.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns><see langword="true"/> when the request completed.</returns>
    Task<bool> SendPlaysAsync(IEnumerable<Play> plays, DateTimeOffset? clientNow = null, CancellationToken cancellationToken = default);

    /// <summary>Sends a single listening event; the modern replacement for <see cref="PlayAudioAsync"/>.</summary>
    /// <param name="play">The listening event to send.</param>
    /// <param name="clientNow">The client time used when the event has no timestamp. Defaults to the current time.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns><see langword="true"/> when the request completed.</returns>
    Task<bool> SendPlaysAsync(Play play, DateTimeOffset? clientNow = null, CancellationToken cancellationToken = default);

    /// <summary>Reports views of a track's lyrics.</summary>
    /// <param name="views">The lyrics view events.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The processing status, or <see langword="null"/> when unavailable.</returns>
    Task<LyricViewsStatus?> SendLyricViewsAsync(IEnumerable<LyricView> views, CancellationToken cancellationToken = default);

    /// <summary>Reports a single view of a track's lyrics.</summary>
    /// <param name="view">The lyrics view event.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The processing status, or <see langword="null"/> when unavailable.</returns>
    Task<LyricViewsStatus?> SendLyricViewsAsync(LyricView view, CancellationToken cancellationToken = default);

    /// <summary>Gets a track in the shortened v2 representation.</summary>
    /// <param name="trackId">The track identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The track, or <see langword="null"/> when not found.</returns>
    Task<TrackV2?> GetV2Async(string trackId, CancellationToken cancellationToken = default);

    /// <summary>Gets several tracks in the shortened v2 representation in one request.</summary>
    /// <param name="trackIds">The track identifiers.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The tracks and per-track errors, or <see langword="null"/> when unavailable.</returns>
    Task<TracksV2?> GetManyV2Async(IEnumerable<string> trackIds, CancellationToken cancellationToken = default);

    /// <summary>Gets the entities similar to a track.</summary>
    /// <param name="trackId">The track identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The similar entities, or <see langword="null"/> when none are available.</returns>
    Task<TrackSimilarEntities?> GetSimilarEntitiesAsync(string trackId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Downloads a rendition returned by <see cref="GetFileInfoAsync"/> into a stream, decrypting an
    /// <c>encraw</c> file on the fly. The data is streamed, never buffered whole, and the container
    /// is left as delivered.
    /// </summary>
    /// <param name="file">The rendition to download.</param>
    /// <param name="destination">The stream that receives the (decrypted) file.</param>
    /// <param name="cancellationToken">A token to cancel the download.</param>
    /// <exception cref="YandexMusicApiException">The server answered with an error status.</exception>
    Task DownloadAsync(TrackFileDownloadInfo file, Stream destination, CancellationToken cancellationToken = default);

    /// <summary>
    /// Streams a rendition into <paramref name="destination"/> starting from an arbitrary byte,
    /// decrypting <c>encraw</c> files on the fly. After a connection drop the transfer resumes from
    /// the next byte; mirror URLs are rotated and an expired link is refreshed once through the
    /// file-info endpoint.
    /// </summary>
    /// <param name="file">The rendition to stream; it is not modified when its link is refreshed.</param>
    /// <param name="destination">The stream that receives the (decrypted) file.</param>
    /// <param name="startByte">The zero-based byte number to start from. Defaults to the start of the file.</param>
    /// <param name="cancellationToken">A token to cancel the transfer.</param>
    /// <returns>A task that completes when the whole file (or the rest of it) has been written.</returns>
    Task StreamAsync(TrackFileDownloadInfo file, Stream destination, long startByte = 0, CancellationToken cancellationToken = default);

    /// <summary>Gets the size of a rendition in bytes without downloading the file.</summary>
    /// <param name="file">The rendition whose size to query.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The file size in bytes.</returns>
    Task<long> GetSizeAsync(TrackFileDownloadInfo file, CancellationToken cancellationToken = default);

    /// <summary>Gets supplementary information for a track, such as its lyrics.</summary>
    /// <param name="trackId">The track identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The supplement, or <see langword="null"/> if none is available.</returns>
    Task<TrackSupplement?> GetSupplementAsync(string trackId, CancellationToken cancellationToken = default);

    /// <summary>Gets tracks similar to the given track.</summary>
    /// <param name="trackId">The track identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The track and its similar tracks, or <see langword="null"/> if none are available.</returns>
    Task<SimilarTracks?> GetSimilarAsync(string trackId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the lyrics metadata for a track. Requires authentication. The returned
    /// <see cref="TrackLyrics.DownloadUrl"/> hosts the actual text.
    /// </summary>
    /// <remarks>
    /// As of 2026-08 the server rejects this endpoint's request signature ("Invalid Sign") even when
    /// it is computed exactly like the reference implementations do, so the call currently fails with
    /// 403. Prefer <see cref="GetSupplementAsync"/>: its response carries the lyrics text directly.
    /// </remarks>
    /// <param name="trackId">The track identifier.</param>
    /// <param name="format">The lyrics format. Known values: <c>TEXT</c> (plain) and <c>LRC</c> (timed).</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The lyrics metadata, or <see langword="null"/> if the track has no lyrics.</returns>
    Task<TrackLyrics?> GetLyricsAsync(string trackId, string format = "TEXT", CancellationToken cancellationToken = default);

    /// <summary>Gets extended information about a track, including related tracks and aliases.</summary>
    /// <param name="trackId">The track identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The full information, or <see langword="null"/> if it is unavailable.</returns>
    Task<TrackFullInfo?> GetFullInfoAsync(string trackId, CancellationToken cancellationToken = default);

    /// <summary>Gets the trailer of a track (used by podcasts and audiobooks).</summary>
    /// <param name="trackId">The track identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The trailer, or <see langword="null"/> if the track has none.</returns>
    Task<TrackTrailer?> GetTrailerAsync(string trackId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reports playback progress for a track. Used to keep the "recently played" history and playback
    /// position in sync. Requires authentication.
    /// </summary>
    /// <param name="options">The playback report.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns><see langword="true"/> when the server accepted the report.</returns>
    Task<bool> PlayAudioAsync(PlayAudioOptions options, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the Alice shot or advertisement to play after a track. When <paramref name="context"/> is
    /// <c>playlist</c>, <paramref name="contextItem"/> must be <c>{ownerId}:{playlistId}</c>.
    /// </summary>
    /// <param name="nextTrackId">The identifier of the track about to play.</param>
    /// <param name="contextItem">The context identifier (for a playlist, <c>{ownerId}:{playlistId}</c>).</param>
    /// <param name="prevTrackId">The identifier of the track that just finished, when known.</param>
    /// <param name="context">The context the playback originates from. Known value: <c>playlist</c>.</param>
    /// <param name="types">What to return after the track. Known values: <c>shot</c>, <c>ad</c>.</param>
    /// <param name="from">Where the user entered the context from.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The shot event, or <see langword="null"/> if none is available.</returns>
    Task<ShotEvent?> GetAfterTrackAsync(
        string nextTrackId,
        string contextItem,
        string? prevTrackId = null,
        string context = "playlist",
        string types = "shot",
        string from = "mobile-landing-origin-default",
        CancellationToken cancellationToken = default);
}
