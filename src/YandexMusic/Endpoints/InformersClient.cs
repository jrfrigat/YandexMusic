using YandexMusic.Http;
using YandexMusic.Models.Informers;

namespace YandexMusic.Endpoints;

/// <summary>The default <see cref="IInformersClient"/> implementation.</summary>
internal sealed class InformersClient : IInformersClient
{
    private readonly IYandexMusicConnection _connection;

    /// <summary>Initializes a new informers endpoint over the shared connection.</summary>
    /// <param name="connection">The request engine.</param>
    public InformersClient(IYandexMusicConnection connection)
    {
        _connection = connection;
    }

    /// <inheritdoc />
    public async Task<PlayerInformers?> GetPlayerInformersAsync(
        IReadOnlyList<PlayerInformerTrack> tracks,
        string? locations = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(tracks);
        foreach (var track in tracks)
        {
            if (track is null)
            {
                throw new ArgumentException("Track entries must not be null.", nameof(tracks));
            }
        }

        using var content = JsonBody.FromObject(writer =>
        {
            writer.WriteStartArray("tracks");
            foreach (var track in tracks)
            {
                writer.WriteStartObject();
                if (track.TrackId is not null)
                {
                    writer.WriteString("trackId", track.TrackId);
                }

                if (track.ArtistIds is not null)
                {
                    writer.WriteStartArray("artistIds");
                    foreach (var artistId in track.ArtistIds)
                    {
                        writer.WriteStringValue(artistId);
                    }

                    writer.WriteEndArray();
                }

                if (track.AlbumId is not null)
                {
                    writer.WriteString("albumId", track.AlbumId);
                }

                writer.WriteEndObject();
            }

            writer.WriteEndArray();
        });

        var url = "/player-informers";
        if (locations is not null)
        {
            url += $"?locations={Uri.EscapeDataString(locations)}";
        }

        return await _connection
            .PostAsync<PlayerInformers>(url, content, cancellationToken)
            .ConfigureAwait(false);
    }
}
