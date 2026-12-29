using YandexMusic.Models.Promo;

namespace YandexMusic.Endpoints;

/// <summary>Endpoints for promotional campaigns, banners shown in blocks and promotional cards.</summary>
public interface IPromoClient
{
    /// <summary>Gets the state of a promotional album campaign.</summary>
    /// <param name="albumId">The album identifier.</param>
    /// <param name="campaignId">The promotional campaign identifier, when applicable.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The promotional album state, or <see langword="null"/> when unavailable.</returns>
    Task<PromoAlbum?> GetAlbumAsync(string albumId, string? campaignId = null, CancellationToken cancellationToken = default);

    /// <summary>Reports the user's reaction to a promotional offer.</summary>
    /// <param name="reaction">The reaction value.</param>
    /// <param name="yclid">The Yandex Direct click identifier, when present.</param>
    /// <param name="campaignId">The promotional campaign identifier, when present.</param>
    /// <param name="trackId">The track identifier the reaction applies to, when present.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns><see langword="true"/> when the reaction was sent.</returns>
    Task<bool> SendFeedbackAsync(
        string reaction,
        string? yclid = null,
        string? campaignId = null,
        string? trackId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the promotional album banners shown in a block.</summary>
    /// <param name="deduplicateNewReleases">Whether new-release banners are deduplicated, when requested.</param>
    /// <param name="impId">The impression identifier, when present.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The banners and their reporting data, or <see langword="null"/> when none are available.</returns>
    Task<PromoBanners?> GetBlockBannersAsync(
        bool? deduplicateNewReleases = null,
        string? impId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the promotional cards of a campaign.</summary>
    /// <param name="cardsId">The promotional cards identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The promotional cards, or <see langword="null"/> when unavailable.</returns>
    Task<PromoCards?> GetCardsAsync(string cardsId, CancellationToken cancellationToken = default);
}
