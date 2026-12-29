using YandexMusic.Models.RadioRegions;

namespace YandexMusic.Endpoints;

/// <summary>Endpoints for the regions where broadcast (FM) radio is available.</summary>
public interface IRadioRegionsClient
{
    /// <summary>Gets the landing list of regions where broadcast radio is available.</summary>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The regions, or <see langword="null"/> when the API returns none.</returns>
    Task<RadioRegions?> GetRegionsAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets one broadcast radio region by its slug.</summary>
    /// <param name="regionId">The region slug (<see cref="RadioRegion.Slug"/>).</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The region, or <see langword="null"/> when it does not exist.</returns>
    Task<RadioRegion?> GetRegionAsync(string regionId, CancellationToken cancellationToken = default);

    /// <summary>Gets the broadcast radio region the server has picked for the current user.</summary>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The user's region, or <see langword="null"/> when the API returns none.</returns>
    Task<RadioUserRegion?> GetUserRegionAsync(CancellationToken cancellationToken = default);
}
