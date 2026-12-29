using YandexMusic.Http;
using YandexMusic.Models.RadioRegions;

namespace YandexMusic.Endpoints;

/// <summary>The default <see cref="IRadioRegionsClient"/> implementation.</summary>
internal sealed class RadioRegionsClient : IRadioRegionsClient
{
    private readonly IYandexMusicConnection _connection;

    /// <summary>Initializes a new radio regions endpoint over the shared connection.</summary>
    /// <param name="connection">The request engine.</param>
    public RadioRegionsClient(IYandexMusicConnection connection)
    {
        _connection = connection;
    }

    /// <inheritdoc />
    public Task<RadioRegions?> GetRegionsAsync(CancellationToken cancellationToken = default)
        => _connection.GetAsync<RadioRegions>("/radio/v1/regions/landing", cancellationToken);

    /// <inheritdoc />
    public Task<RadioRegion?> GetRegionAsync(string regionId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(regionId);
        return _connection.GetAsync<RadioRegion>(
            $"/radio/v1/regions/{Uri.EscapeDataString(regionId)}",
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<RadioUserRegion?> GetUserRegionAsync(CancellationToken cancellationToken = default)
        => _connection.GetAsync<RadioUserRegion>("/radio/v1/user/region", cancellationToken);
}
