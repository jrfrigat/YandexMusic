using YandexMusic.Http;
using YandexMusic.Models.TrackFilters;

namespace YandexMusic.Endpoints;

/// <summary>The default <see cref="ITrackFiltersClient"/> implementation.</summary>
internal sealed class TrackFiltersClient : ITrackFiltersClient
{
    private readonly IYandexMusicConnection _connection;

    /// <summary>Initializes a new track filters endpoint over the shared connection.</summary>
    /// <param name="connection">The request engine.</param>
    public TrackFiltersClient(IYandexMusicConnection connection)
    {
        _connection = connection;
    }

    /// <inheritdoc />
    public Task<TrackFilter?> GetAsync(string filterId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filterId);
        return _connection.GetAsync<TrackFilter>($"/filters/{Uri.EscapeDataString(filterId)}", cancellationToken);
    }

    /// <inheritdoc />
    public Task<TrackFilters?> GetForTracksAsync(IEnumerable<string> trackIds, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(trackIds);
        var ids = trackIds.ToList();

        using var content = JsonBody.FromObject(writer =>
        {
            writer.WritePropertyName("trackIds");
            writer.WriteStartArray();
            foreach (var id in ids)
            {
                writer.WriteStringValue(id);
            }

            writer.WriteEndArray();
        });

        return _connection.PostAsync<TrackFilters>("/filters/tracks", content, cancellationToken);
    }
}
