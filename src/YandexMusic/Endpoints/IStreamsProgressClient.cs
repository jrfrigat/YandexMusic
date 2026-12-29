using YandexMusic.Models.StreamProgress;

namespace YandexMusic.Endpoints;

/// <summary>Endpoints for the listening positions of podcast episodes and audiobook chapters.</summary>
public interface IStreamsProgressClient
{
    /// <summary>
    /// Synchronizes listening positions: sends the local changes and returns changes from other
    /// devices. Pass the <see cref="StreamsProgress.LastSyncTimestamp"/> of the previous response on
    /// the next call.
    /// </summary>
    /// <param name="lastSyncTimestamp">
    /// The timestamp of the previous sync in ISO 8601 form, or <see langword="null"/> to request all
    /// positions.
    /// </param>
    /// <param name="trackStreams">The changed positions to send, or <see langword="null"/> for none.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The changed positions, or <see langword="null"/> when unavailable.</returns>
    Task<StreamsProgress?> SyncAsync(
        string? lastSyncTimestamp = null,
        IEnumerable<TrackStream>? trackStreams = null,
        CancellationToken cancellationToken = default);

    /// <summary>Saves the current listening position of an episode or chapter.</summary>
    /// <param name="trackId">The track identifier.</param>
    /// <param name="positionSec">The listening position in seconds.</param>
    /// <param name="trackLengthSec">The total track length in seconds.</param>
    /// <param name="finished">Whether the track has been listened to the end.</param>
    /// <param name="timestamp">The event time; defaults to the current time.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns><see langword="true"/> when the request completed.</returns>
    Task<bool> SaveCurrentAsync(
        string trackId,
        double positionSec,
        double trackLengthSec,
        bool finished = false,
        DateTimeOffset? timestamp = null,
        CancellationToken cancellationToken = default);

    /// <summary>Marks an episode or chapter as finished.</summary>
    /// <param name="trackId">The track identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns><see langword="true"/> when the request completed.</returns>
    Task<bool> MarkFinishedAsync(string trackId, CancellationToken cancellationToken = default);

    /// <summary>Removes the finished mark from an episode or chapter.</summary>
    /// <param name="trackId">The track identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns><see langword="true"/> when the request completed.</returns>
    Task<bool> MarkUnfinishedAsync(string trackId, CancellationToken cancellationToken = default);

    /// <summary>Marks a podcast or audiobook as finished as a whole.</summary>
    /// <param name="albumId">The album identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns><see langword="true"/> when the request completed.</returns>
    Task<bool> MarkAlbumFinishedAsync(string albumId, CancellationToken cancellationToken = default);

    /// <summary>Removes the finished mark from a podcast or audiobook as a whole.</summary>
    /// <param name="albumId">The album identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns><see langword="true"/> when the request completed.</returns>
    Task<bool> MarkAlbumUnfinishedAsync(string albumId, CancellationToken cancellationToken = default);
}
