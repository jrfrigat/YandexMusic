using YandexMusic.Models.Recap;

namespace YandexMusic.Endpoints;

/// <summary>Endpoints for recap (year-in-review) slides for the user, kids, artists, podcasts and campaigns.</summary>
public interface IRecapClient
{
    /// <summary>Gets the signed-in user's recap slides.</summary>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The user's recap, or <see langword="null"/> when none is available.</returns>
    Task<RecapSlides?> GetUserAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets the children's recap slides.</summary>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The children's recap, or <see langword="null"/> when none is available.</returns>
    Task<RecapSlides?> GetKidsAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets the recap slides for an artist.</summary>
    /// <param name="artistId">The artist identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The artist's recap, or <see langword="null"/> when none is available.</returns>
    Task<RecapSlides?> GetArtistAsync(string artistId, CancellationToken cancellationToken = default);

    /// <summary>Gets the recap slides for a podcast.</summary>
    /// <param name="podcastId">The podcast identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The podcast's recap, or <see langword="null"/> when none is available.</returns>
    Task<RecapSlides?> GetPodcastAsync(string podcastId, CancellationToken cancellationToken = default);

    /// <summary>Gets the special recap slides of a campaign.</summary>
    /// <param name="campaignId">The campaign identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The campaign's recap, or <see langword="null"/> when none is available.</returns>
    Task<RecapSlides?> GetSpecialAsync(string campaignId, CancellationToken cancellationToken = default);
}
