using YandexMusic.Models.WaveRooms;

namespace YandexMusic.Endpoints;

/// <summary>
/// Endpoints for wave rooms: shared waves that several users listen to together, whose
/// recommendations are selected for all members at once.
/// </summary>
public interface IWaveRoomsClient
{
    /// <summary>Gets the rooms of the signed-in user.</summary>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The rooms, or an empty list when there are none.</returns>
    Task<IReadOnlyList<WaveRoom>> GetRoomsAsync(CancellationToken cancellationToken = default);

    /// <summary>Creates a room. The API answers <c>ROOM_LIMIT_EXCEEDED</c> when the user owns too many rooms.</summary>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The created room, or <see langword="null"/> when the API returns none.</returns>
    Task<WaveRoom?> CreateRoomAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets one room by its identifier.</summary>
    /// <param name="roomId">The room identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The room, or <see langword="null"/> when it does not exist.</returns>
    Task<WaveRoom?> GetRoomAsync(string roomId, CancellationToken cancellationToken = default);

    /// <summary>Renames a room.</summary>
    /// <param name="roomId">The room identifier.</param>
    /// <param name="name">The new room name.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The updated room, or <see langword="null"/> when the API returns none.</returns>
    Task<WaveRoom?> RenameRoomAsync(string roomId, string name, CancellationToken cancellationToken = default);

    /// <summary>
    /// Joins a room. The API answers <c>ROOM_DUPLICATION</c> when the user is already a member of a
    /// room with the same wave.
    /// </summary>
    /// <param name="roomId">The room identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The room after joining, or <see langword="null"/> when the API returns none.</returns>
    Task<WaveRoom?> EnterRoomAsync(string roomId, CancellationToken cancellationToken = default);

    /// <summary>Leaves a room.</summary>
    /// <param name="roomId">The room identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns><see langword="true"/> when the request succeeded; the response body is not used.</returns>
    Task<bool> ExitRoomAsync(string roomId, CancellationToken cancellationToken = default);

    /// <summary>Finds a room by one seed of its shared wave.</summary>
    /// <param name="seed">The shared wave seed.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The room reference, or <see langword="null"/> when no room matches.</returns>
    Task<WaveRoomReference?> ResolveRoomAsync(string seed, CancellationToken cancellationToken = default);

    /// <summary>Finds a room by the seed lists of its shared wave, one per member.</summary>
    /// <param name="seeds">The shared wave seeds.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The room reference, or <see langword="null"/> when no room matches.</returns>
    Task<WaveRoomReference?> ResolveRoomAsync(IEnumerable<string> seeds, CancellationToken cancellationToken = default);
}
