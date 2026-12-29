using System.Globalization;
using System.Text.Json;
using YandexMusic.Http;
using YandexMusic.Models.StreamProgress;
using YandexMusic.Serialization;

namespace YandexMusic.Endpoints;

/// <summary>The default <see cref="IStreamsProgressClient"/> implementation.</summary>
internal sealed class StreamsProgressClient : IStreamsProgressClient
{
    private const string FirstSyncTimestamp = "1970-01-01T00:00:00.000Z";
    private readonly IYandexMusicConnection _connection;

    /// <summary>Initializes a new streams progress endpoint over the shared connection.</summary>
    /// <param name="connection">The request engine.</param>
    public StreamsProgressClient(IYandexMusicConnection connection)
    {
        _connection = connection;
    }

    /// <inheritdoc />
    public Task<StreamsProgress?> SyncAsync(
        string? lastSyncTimestamp = null,
        IEnumerable<TrackStream>? trackStreams = null,
        CancellationToken cancellationToken = default)
    {
        var streams = trackStreams?.ToList() ?? [];
        foreach (var stream in streams)
        {
            ArgumentNullException.ThrowIfNull(stream);
        }

        var timestamp = string.IsNullOrEmpty(lastSyncTimestamp) ? FirstSyncTimestamp : lastSyncTimestamp;
        using var content = JsonBody.FromObject(writer =>
        {
            writer.WriteString("lastSyncTimestamp", timestamp);
            writer.WritePropertyName("trackStreams");
            writer.WriteStartArray();
            foreach (var stream in streams)
            {
                JsonSerializer.Serialize(writer, stream, YandexMusicJson.TypeInfo<TrackStream>());
            }

            writer.WriteEndArray();
        });

        return _connection.PostAsync<StreamsProgress>("/streams/progress/sync", content, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> SaveCurrentAsync(
        string trackId,
        double positionSec,
        double trackLengthSec,
        bool finished = false,
        DateTimeOffset? timestamp = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(trackId);

        var url =
            $"/streams/progress/save-current?trackId={Uri.EscapeDataString(trackId)}" +
            $"&positionSec={positionSec.ToString(CultureInfo.InvariantCulture)}" +
            $"&trackLengthSec={trackLengthSec.ToString(CultureInfo.InvariantCulture)}" +
            $"&finished={(finished ? "true" : "false")}" +
            $"&timestamp={Uri.EscapeDataString(JsonBody.FormatTimestamp(timestamp))}";

        _ = await _connection.PostAsync<JsonElement>(url, null, cancellationToken).ConfigureAwait(false);
        return true;
    }

    /// <inheritdoc />
    public Task<bool> MarkFinishedAsync(string trackId, CancellationToken cancellationToken = default)
        => PostTrackActionAsync("/streams/progress/mark-finished", trackId, cancellationToken);

    /// <inheritdoc />
    public Task<bool> MarkUnfinishedAsync(string trackId, CancellationToken cancellationToken = default)
        => PostTrackActionAsync("/streams/progress/mark-unfinished", trackId, cancellationToken);

    /// <inheritdoc />
    public async Task<bool> MarkAlbumFinishedAsync(string albumId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(albumId);
        _ = await _connection
            .PostAsync<JsonElement>($"/streams/progress/mark-album-finished?albumId={Uri.EscapeDataString(albumId)}", null, cancellationToken)
            .ConfigureAwait(false);
        return true;
    }

    /// <inheritdoc />
    public async Task<bool> MarkAlbumUnfinishedAsync(string albumId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(albumId);
        _ = await _connection
            .PostAsync<JsonElement>($"/streams/progress/mark-album-unfinished?albumId={Uri.EscapeDataString(albumId)}", null, cancellationToken)
            .ConfigureAwait(false);
        return true;
    }

    private async Task<bool> PostTrackActionAsync(string path, string trackId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(trackId);
        _ = await _connection
            .PostAsync<JsonElement>($"{path}?trackId={Uri.EscapeDataString(trackId)}", null, cancellationToken)
            .ConfigureAwait(false);
        return true;
    }
}
