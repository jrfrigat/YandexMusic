using System.Text.Json;
using YandexMusic.Http;
using YandexMusic.Models.WaveRooms;

namespace YandexMusic.Endpoints;

/// <summary>The default <see cref="IWaveRoomsClient"/> implementation.</summary>
internal sealed class WaveRoomsClient : IWaveRoomsClient
{
    private readonly IYandexMusicConnection _connection;

    /// <summary>Initializes a new wave rooms endpoint over the shared connection.</summary>
    /// <param name="connection">The request engine.</param>
    public WaveRoomsClient(IYandexMusicConnection connection)
    {
        _connection = connection;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<WaveRoom>> GetRoomsAsync(CancellationToken cancellationToken = default)
    {
        var rooms = await _connection
            .GetAsync<List<WaveRoom>>("/wave/rooms", cancellationToken)
            .ConfigureAwait(false);

        return rooms ?? (IReadOnlyList<WaveRoom>)[];
    }

    /// <inheritdoc />
    public Task<WaveRoom?> CreateRoomAsync(CancellationToken cancellationToken = default)
        => _connection.PostAsync<WaveRoom>("/wave/rooms", null, cancellationToken);

    /// <inheritdoc />
    public Task<WaveRoom?> GetRoomAsync(string roomId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(roomId);
        return _connection.GetAsync<WaveRoom>(RoomPath(roomId), cancellationToken);
    }

    /// <inheritdoc />
    public Task<WaveRoom?> RenameRoomAsync(string roomId, string name, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(roomId);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        using var content = JsonBody.FromObject(writer => writer.WriteString("name", name));
        return _connection.PutAsync<WaveRoom>(RoomPath(roomId), content, cancellationToken);
    }

    /// <inheritdoc />
    public Task<WaveRoom?> EnterRoomAsync(string roomId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(roomId);
        return _connection.PutAsync<WaveRoom>($"{RoomPath(roomId)}/enter", null, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> ExitRoomAsync(string roomId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(roomId);

        _ = await _connection
            .PutAsync<JsonElement>($"{RoomPath(roomId)}/exit", null, cancellationToken)
            .ConfigureAwait(false);

        return true;
    }

    /// <inheritdoc />
    public Task<WaveRoomReference?> ResolveRoomAsync(string seed, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(seed);
        return PutResolveAsync([seed], cancellationToken);
    }

    /// <inheritdoc />
    public Task<WaveRoomReference?> ResolveRoomAsync(IEnumerable<string> seeds, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(seeds);

        var list = seeds.ToList();
        foreach (var seed in list)
        {
            if (string.IsNullOrWhiteSpace(seed))
            {
                throw new ArgumentException("A room seed cannot be empty.", nameof(seeds));
            }
        }

        return PutResolveAsync(list, cancellationToken);
    }

    private async Task<WaveRoomReference?> PutResolveAsync(IReadOnlyList<string> seeds, CancellationToken cancellationToken)
    {
        using var content = JsonBody.FromObject(writer =>
        {
            writer.WriteStartArray("seeds");
            foreach (var seed in seeds)
            {
                writer.WriteStringValue(seed);
            }

            writer.WriteEndArray();
        });

        return await _connection
            .PutAsync<WaveRoomReference>("/wave/rooms/resolve", content, cancellationToken)
            .ConfigureAwait(false);
    }

    private static string RoomPath(string roomId) => $"/wave/rooms/{Uri.EscapeDataString(roomId)}";
}
