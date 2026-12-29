using YandexMusic.Models.Informers;

namespace YandexMusic.Endpoints;

/// <summary>Endpoints for the informers shown in the player for tracks.</summary>
public interface IInformersClient
{
    /// <summary>Gets the player informers for the given tracks.</summary>
    /// <param name="tracks">The tracks to build informers for.</param>
    /// <param name="locations">The location or location list the informers are requested for, when restricted.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The informers for the tracks, or <see langword="null"/> when none are available.</returns>
    Task<PlayerInformers?> GetPlayerInformersAsync(
        IReadOnlyList<PlayerInformerTrack> tracks,
        string? locations = null,
        CancellationToken cancellationToken = default);
}
