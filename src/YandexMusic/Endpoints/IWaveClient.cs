using YandexMusic.Models.Radio;

namespace YandexMusic.Endpoints;

/// <summary>
/// Endpoints for waves beyond last-wave and settings: the wave collection, liking waves,
/// resolving several waves at once, share links and the wave presentation assets.
/// </summary>
public interface IWaveClient
{
    /// <summary>Gets a page of the user's wave collection: liked waves and shared rooms.</summary>
    /// <param name="filter">Which entries to return. Known values: <c>all</c>, <c>liked</c>, <c>rooms</c>. Defaults to all.</param>
    /// <param name="size">The number of entries per page.</param>
    /// <param name="pageToken">The token from <see cref="CollectionWaves.NextPageToken"/> that opens the next page.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The page of waves, or <see langword="null"/> when the API returns none.</returns>
    Task<CollectionWaves?> CollectionWavesAsync(
        string? filter = null,
        int? size = null,
        string? pageToken = null,
        CancellationToken cancellationToken = default);

    /// <summary>Adds waves to the user's liked waves.</summary>
    /// <param name="waves">The waves, each given as its list of seeds, for example <c>['genre:rock', 'settingDiversity:discover']</c>.</param>
    /// <param name="timestamp">The action time in ISO 8601 form, shared by all waves; defaults to the server time when omitted.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns><see langword="true"/> when the request succeeded; the response body is not used.</returns>
    Task<bool> LikeCollectionWaveAsync(
        IEnumerable<IEnumerable<string>> waves,
        string? timestamp = null,
        CancellationToken cancellationToken = default);

    /// <summary>Removes waves from the user's liked waves.</summary>
    /// <param name="waves">The waves, each given as its list of seeds.</param>
    /// <param name="timestamp">The action time in ISO 8601 form, shared by all waves; defaults to the server time when omitted.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns><see langword="true"/> when the request succeeded; the response body is not used.</returns>
    Task<bool> UnlikeCollectionWaveAsync(
        IEnumerable<IEnumerable<string>> waves,
        string? timestamp = null,
        CancellationToken cancellationToken = default);

    /// <summary>Looks up several waves by their seed lists in one request.</summary>
    /// <param name="waves">The waves, each given as its list of seeds.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The found waves and the resolution errors, or <see langword="null"/> when the API returns none.</returns>
    Task<WaveBatch?> GetWavesBatchAsync(
        IEnumerable<IEnumerable<string>> waves,
        CancellationToken cancellationToken = default);

    /// <summary>Creates a share link for a wave given as a single seed.</summary>
    /// <param name="seed">The wave seed, for example <c>artist:12345</c>.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The share link identifier, or <see langword="null"/> when the API returns none.</returns>
    Task<WaveShareLink?> CreateWaveShareAsync(string seed, CancellationToken cancellationToken = default);

    /// <summary>Creates a share link for a wave given as a list of seeds.</summary>
    /// <param name="seeds">The wave seeds, for example <c>genre:rock</c> and <c>settingDiversity:discover</c>.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The share link identifier, or <see langword="null"/> when the API returns none.</returns>
    Task<WaveShareLink?> CreateWaveShareAsync(IEnumerable<string> seeds, CancellationToken cancellationToken = default);

    /// <summary>Gets the wave behind a share link.</summary>
    /// <param name="shareId">The share link identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The shared wave, or <see langword="null"/> when the link is unknown.</returns>
    Task<WaveShare?> GetWaveShareAsync(string shareId, CancellationToken cancellationToken = default);

    /// <summary>Gets the animations and background assets used to present the wave.</summary>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The wave assets, or <see langword="null"/> when the API returns none.</returns>
    Task<WaveAnimations?> GetWaveAnimationsAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets the button that starts a wave from the user's collection.</summary>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The wave button, or <see langword="null"/> when the API returns none.</returns>
    Task<WaveButton?> GetWaveButtonAsync(CancellationToken cancellationToken = default);
}
