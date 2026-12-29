using YandexMusic.Http;
using YandexMusic.Models.Recap;

namespace YandexMusic.Endpoints;

/// <summary>The default <see cref="IRecapClient"/> implementation.</summary>
internal sealed class RecapClient : IRecapClient
{
    private readonly IYandexMusicConnection _connection;

    /// <summary>Initializes a new recap endpoint over the shared connection.</summary>
    /// <param name="connection">The request engine.</param>
    public RecapClient(IYandexMusicConnection connection)
    {
        _connection = connection;
    }

    /// <inheritdoc />
    public Task<RecapSlides?> GetUserAsync(CancellationToken cancellationToken = default)
        => _connection.GetAsync<RecapSlides>("/recap-slides/user", cancellationToken);

    /// <inheritdoc />
    public Task<RecapSlides?> GetKidsAsync(CancellationToken cancellationToken = default)
        => _connection.GetAsync<RecapSlides>("/recap-slides/kids", cancellationToken);

    /// <inheritdoc />
    public Task<RecapSlides?> GetArtistAsync(string artistId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(artistId);
        return _connection.GetAsync<RecapSlides>(
            $"/recap-slides/artist/{Uri.EscapeDataString(artistId)}",
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<RecapSlides?> GetPodcastAsync(string podcastId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(podcastId);
        return _connection.GetAsync<RecapSlides>(
            $"/recap-slides/podcast/{Uri.EscapeDataString(podcastId)}",
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<RecapSlides?> GetSpecialAsync(string campaignId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(campaignId);
        return _connection.GetAsync<RecapSlides>(
            $"/recap-slides/special/{Uri.EscapeDataString(campaignId)}",
            cancellationToken);
    }
}
