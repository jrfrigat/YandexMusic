using System.Text.Json;
using YandexMusic.Http;
using YandexMusic.Models.Promo;

namespace YandexMusic.Endpoints;

/// <summary>The default <see cref="IPromoClient"/> implementation.</summary>
internal sealed class PromoClient : IPromoClient
{
    private readonly IYandexMusicConnection _connection;

    /// <summary>Initializes a new promo endpoint over the shared connection.</summary>
    /// <param name="connection">The request engine.</param>
    public PromoClient(IYandexMusicConnection connection)
    {
        _connection = connection;
    }

    /// <inheritdoc />
    public Task<PromoAlbum?> GetAlbumAsync(string albumId, string? campaignId = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(albumId);

        var url = $"/promo/albums/{Uri.EscapeDataString(albumId)}";
        if (campaignId is not null)
        {
            url += $"?campaignId={Uri.EscapeDataString(campaignId)}";
        }

        return _connection.GetAsync<PromoAlbum>(url, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> SendFeedbackAsync(
        string reaction,
        string? yclid = null,
        string? campaignId = null,
        string? trackId = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reaction);

        using var content = JsonBody.FromObject(writer =>
        {
            writer.WriteString("reaction", reaction);
            if (yclid is not null)
            {
                writer.WriteString("yclid", yclid);
            }

            if (campaignId is not null)
            {
                writer.WriteString("campaignId", campaignId);
            }

            if (trackId is not null)
            {
                writer.WriteString("trackId", trackId);
            }
        });

        _ = await _connection
            .PostAsync<JsonElement>("/promo/feedback", content, cancellationToken)
            .ConfigureAwait(false);

        return true;
    }

    /// <inheritdoc />
    public Task<PromoBanners?> GetBlockBannersAsync(
        bool? deduplicateNewReleases = null,
        string? impId = null,
        CancellationToken cancellationToken = default)
    {
        var query = new List<string>();
        if (deduplicateNewReleases is { } deduplicate)
        {
            query.Add($"deduplicateNewReleases={(deduplicate ? "true" : "false")}");
        }

        if (impId is not null)
        {
            query.Add($"impId={Uri.EscapeDataString(impId)}");
        }

        var url = "/promo/block/banners" + (query.Count > 0 ? "?" + string.Join("&", query) : string.Empty);
        return _connection.GetAsync<PromoBanners>(url, cancellationToken);
    }

    /// <inheritdoc />
    public Task<PromoCards?> GetCardsAsync(string cardsId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cardsId);
        return _connection.GetAsync<PromoCards>($"/rewind/cards/promo/{Uri.EscapeDataString(cardsId)}", cancellationToken);
    }
}
