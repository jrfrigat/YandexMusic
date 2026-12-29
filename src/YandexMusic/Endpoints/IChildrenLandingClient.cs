using YandexMusic.Models.Catalogue;
using YandexMusic.Models.Landing;

namespace YandexMusic.Endpoints;

/// <summary>Endpoints for the children's section and the kids' collection.</summary>
public interface IChildrenLandingClient
{
    /// <summary>Gets the root catalogue of the children's section.</summary>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The catalogue, or <see langword="null"/> when none is available.</returns>
    Task<Catalogue?> GetCatalogueAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets a category catalogue of the children's section.</summary>
    /// <param name="categoryId">The category identifier (for example <c>fairytales</c>, <c>podcasts</c> or <c>songs</c>).</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The category catalogue, or <see langword="null"/> when it does not exist.</returns>
    Task<Catalogue?> GetCategoryAsync(string categoryId, CancellationToken cancellationToken = default);

    /// <summary>Gets an editorial selection of children's albums.</summary>
    /// <param name="categoryId">The selection identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The album identifiers of the selection, or <see langword="null"/> when none are available.</returns>
    Task<EditorialAlbums?> GetEditorialAlbumsAsync(string categoryId, CancellationToken cancellationToken = default);

    /// <summary>Gets an editorial selection of children's playlists.</summary>
    /// <param name="categoryId">The selection identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The playlist references of the selection, or <see langword="null"/> when none are available.</returns>
    Task<EditorialPlaylists?> GetEditorialPlaylistsAsync(string categoryId, CancellationToken cancellationToken = default);

    /// <summary>Gets a page of the user's liked albums from the children's collection.</summary>
    /// <param name="page">The zero-based page index.</param>
    /// <param name="pageSize">The number of items per page.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The items page, or <see langword="null"/> when unavailable.</returns>
    Task<LandingItems?> GetLikedAlbumsAsync(int page = 0, int pageSize = 20, CancellationToken cancellationToken = default);

    /// <summary>Gets a page of the user's liked playlists from the children's collection.</summary>
    /// <param name="page">The zero-based page index.</param>
    /// <param name="pageSize">The number of items per page.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The items page, or <see langword="null"/> when unavailable.</returns>
    Task<LandingItems?> GetLikedPlaylistsAsync(int page = 0, int pageSize = 20, CancellationToken cancellationToken = default);

    /// <summary>Gets a page of the user's liked tracks from the children's collection.</summary>
    /// <param name="page">The zero-based page index.</param>
    /// <param name="pageSize">The number of items per page.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The items page, or <see langword="null"/> when unavailable.</returns>
    Task<LandingItems?> GetLikedTracksAsync(int page = 0, int pageSize = 20, CancellationToken cancellationToken = default);

    /// <summary>Gets the album identifiers of a children's category.</summary>
    /// <param name="categoryId">The category identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The album references, or <see langword="null"/> when none are available.</returns>
    Task<CategoryAlbums?> GetCategoryAlbumsAsync(string categoryId, CancellationToken cancellationToken = default);

    /// <summary>Gets a compilation of albums in the children's section.</summary>
    /// <param name="compilationId">The compilation identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The album identifiers of the compilation, or <see langword="null"/> when none are available.</returns>
    Task<EditorialAlbums?> GetCompilationAsync(string compilationId, CancellationToken cancellationToken = default);
}
