using YandexMusic.Models.TrackFilters;

namespace YandexMusic.Endpoints;

/// <summary>Endpoints for track filters (named categories that apply to a set of tracks).</summary>
public interface ITrackFiltersClient
{
    /// <summary>Gets a filter by its identifier; the track list is not populated.</summary>
    /// <param name="filterId">The filter identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The filter, or <see langword="null"/> when it does not exist.</returns>
    Task<TrackFilter?> GetAsync(string filterId, CancellationToken cancellationToken = default);

    /// <summary>Gets the filters applicable to a set of tracks.</summary>
    /// <param name="trackIds">The track identifiers.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The matching filters, or <see langword="null"/> when unavailable.</returns>
    Task<TrackFilters?> GetForTracksAsync(IEnumerable<string> trackIds, CancellationToken cancellationToken = default);
}
