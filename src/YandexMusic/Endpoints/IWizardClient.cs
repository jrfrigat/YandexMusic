using YandexMusic.Models.Wizard;

namespace YandexMusic.Endpoints;

/// <summary>Endpoints for the favourite-artists selection wizard.</summary>
public interface IWizardClient
{
    /// <summary>Gets whether the user should be offered the artist selection wizard.</summary>
    /// <param name="entryPoint">The entry point the wizard is opened from, when specified.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The wizard status, or <see langword="null"/> when unavailable.</returns>
    Task<WizardV3Status?> GetStatusAsync(string? entryPoint = null, CancellationToken cancellationToken = default);

    /// <summary>Gets the first artists grid of the wizard.</summary>
    /// <param name="genre">The genre filter; defaults to <c>all</c>.</param>
    /// <param name="matrixWidth">The number of columns in the grid; defaults to <c>9</c>.</param>
    /// <param name="matrixHeight">The number of rows in the grid; defaults to <c>9</c>.</param>
    /// <param name="wizardType">The wizard layout type; defaults to <c>VERTICAL</c>.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The initial artists grid, or <see langword="null"/> when unavailable.</returns>
    Task<WizardInitialArtists?> GetInitialArtistsAsync(
        string genre = "all",
        int matrixWidth = 9,
        int matrixHeight = 9,
        string wizardType = "VERTICAL",
        CancellationToken cancellationToken = default);

    /// <summary>Gets artists similar to the currently selected ones.</summary>
    /// <param name="currentArtists">The selected artists with their grid positions.</param>
    /// <param name="genre">The genre filter; defaults to <c>all</c>.</param>
    /// <param name="wizardType">The wizard layout type; defaults to <c>VERTICAL</c>.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The next artists grid, or <see langword="null"/> when unavailable.</returns>
    Task<WizardSimilarArtists?> GetSimilarArtistsAsync(
        IReadOnlyList<WizardSelectedArtist> currentArtists,
        string genre = "all",
        string wizardType = "VERTICAL",
        CancellationToken cancellationToken = default);

    /// <summary>Gets artists similar to a selected artist after tapping it in the grid.</summary>
    /// <param name="selectedArtist">The tapped artist with its grid position.</param>
    /// <param name="currentArtists">The selected artists with their grid positions.</param>
    /// <param name="genre">The genre filter; defaults to <c>all</c>.</param>
    /// <param name="wizardType">The wizard layout type; defaults to <c>VERTICAL</c>.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The next artists grid, or <see langword="null"/> when unavailable.</returns>
    Task<WizardSimilarArtists?> GetSimilarArtistsByTapAsync(
        WizardSelectedArtist selectedArtist,
        IReadOnlyList<WizardSelectedArtist> currentArtists,
        string genre = "all",
        string wizardType = "VERTICAL",
        CancellationToken cancellationToken = default);

    /// <summary>Marks an artist as liked in the wizard.</summary>
    /// <param name="artistId">The selected artist identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The liked artists and progress, or <see langword="null"/> when unavailable.</returns>
    Task<WizardLikes?> LikeAsync(string artistId, CancellationToken cancellationToken = default);

    /// <summary>Removes the like mark from an artist in the wizard.</summary>
    /// <param name="artistId">The selected artist identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The liked artists and progress, or <see langword="null"/> when unavailable.</returns>
    Task<WizardLikes?> UnlikeAsync(string artistId, CancellationToken cancellationToken = default);

    /// <summary>Closes the wizard without finishing the selection.</summary>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns><see langword="true"/> when the wizard was closed.</returns>
    Task<bool> CloseAsync(CancellationToken cancellationToken = default);

    /// <summary>Finishes the artist selection wizard.</summary>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns><see langword="true"/> when the wizard was finished.</returns>
    Task<bool> FinishAsync(CancellationToken cancellationToken = default);
}
