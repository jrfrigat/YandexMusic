using YandexMusic.Models.Catalogue;

namespace YandexMusic.Endpoints;

/// <summary>Endpoints for the audiobooks and podcasts section (the non-music catalogue).</summary>
public interface INonMusicClient
{
    /// <summary>Gets the root catalogue of books and podcasts.</summary>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The catalogue, or <see langword="null"/> when none is available.</returns>
    Task<Catalogue?> GetCatalogueAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets a catalogue category of books and podcasts.</summary>
    /// <param name="categoryId">The category identifier (for example <c>AUDIOBOOKS_MENU</c> or <c>PODCASTS_MENU</c>).</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The category catalogue, or <see langword="null"/> when it does not exist.</returns>
    Task<Catalogue?> GetCategoryAsync(string categoryId, CancellationToken cancellationToken = default);

    /// <summary>Gets the album identifiers of a non-music category.</summary>
    /// <param name="categoryId">The category identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The album references, or <see langword="null"/> when none are available.</returns>
    Task<CategoryAlbums?> GetCategoryAlbumsAsync(string categoryId, CancellationToken cancellationToken = default);

    /// <summary>Gets an editorial selection of albums in the non-music section.</summary>
    /// <param name="categoryId">The selection identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The album identifiers of the selection, or <see langword="null"/> when none are available.</returns>
    Task<EditorialAlbums?> GetEditorialAlbumsAsync(string categoryId, CancellationToken cancellationToken = default);

    /// <summary>Gets an editorial selection of playlists in the non-music section.</summary>
    /// <param name="categoryId">The selection identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The playlist references of the selection, or <see langword="null"/> when none are available.</returns>
    Task<EditorialPlaylists?> GetEditorialPlaylistsAsync(string categoryId, CancellationToken cancellationToken = default);

    /// <summary>Gets a page of the user's liked books and podcasts.</summary>
    /// <param name="page">The zero-based page index.</param>
    /// <param name="pageSize">The number of items per page.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The bookshelf page, or <see langword="null"/> when unavailable.</returns>
    Task<Bookshelf?> GetLikedAsync(int page = 0, int pageSize = 20, CancellationToken cancellationToken = default);

    /// <summary>Gets a page of the user's recently played books and podcasts.</summary>
    /// <param name="page">The zero-based page index.</param>
    /// <param name="pageSize">The number of items per page.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The bookshelf page, or <see langword="null"/> when unavailable.</returns>
    Task<Bookshelf?> GetRecentlyPlayedAsync(int page = 0, int pageSize = 20, CancellationToken cancellationToken = default);

    /// <summary>Gets the new podcast episodes section.</summary>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The new episodes, or <see langword="null"/> when unavailable.</returns>
    Task<NewEpisodes?> GetNewEpisodesAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets the podcasts chart.</summary>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The chart, or <see langword="null"/> when unavailable.</returns>
    Task<AlbumChart?> GetPodcastsChartAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets the podcasts chart of a category.</summary>
    /// <param name="categoryId">The category identifier (for example <c>comedy</c>).</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The chart, or <see langword="null"/> when unavailable.</returns>
    Task<AlbumChart?> GetPodcastsChartCategoryAsync(string categoryId, CancellationToken cancellationToken = default);

    /// <summary>Gets the overview of the user's bookshelf.</summary>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The bookshelf overview, or <see langword="null"/> when unavailable.</returns>
    Task<BookshelfOverview?> GetBookshelfAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets the "continue listening" block of books and podcasts.</summary>
    /// <param name="type">The content type. Defaults to <c>ALL</c>.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The continue-listening block, or <see langword="null"/> when unavailable.</returns>
    Task<ContinueListen?> GetContinueListenAsync(string type = "ALL", CancellationToken cancellationToken = default);

    /// <summary>Gets a compilation of albums in the non-music section.</summary>
    /// <param name="compilationId">The compilation identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The album identifiers of the compilation, or <see langword="null"/> when none are available.</returns>
    Task<EditorialAlbums?> GetCompilationAsync(string compilationId, CancellationToken cancellationToken = default);

    /// <summary>Gets the description block of an audiobook.</summary>
    /// <param name="albumId">The album identifier of the book.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The description, or <see langword="null"/> when unavailable.</returns>
    Task<NonMusicAbout?> GetBookAboutAsync(string albumId, CancellationToken cancellationToken = default);

    /// <summary>Gets the description block of a podcast.</summary>
    /// <param name="albumId">The album identifier of the podcast.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The description, or <see langword="null"/> when unavailable.</returns>
    Task<NonMusicAbout?> GetPodcastAboutAsync(string albumId, CancellationToken cancellationToken = default);

    /// <summary>Gets the short description block of a podcast episode.</summary>
    /// <param name="trackId">The track identifier of the episode.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The episode description, or <see langword="null"/> when unavailable.</returns>
    Task<NonMusicEpisodeAbout?> GetEpisodeAboutAsync(string trackId, CancellationToken cancellationToken = default);

    /// <summary>Gets the albums chart.</summary>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The chart, or <see langword="null"/> when unavailable.</returns>
    Task<AlbumChart?> GetAlbumsChartAsync(CancellationToken cancellationToken = default);
}
