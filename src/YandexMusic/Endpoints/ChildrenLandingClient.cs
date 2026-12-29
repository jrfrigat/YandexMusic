using System.Globalization;
using YandexMusic.Http;
using YandexMusic.Models.Catalogue;
using YandexMusic.Models.Landing;

namespace YandexMusic.Endpoints;

/// <summary>The default <see cref="IChildrenLandingClient"/> implementation.</summary>
internal sealed class ChildrenLandingClient : IChildrenLandingClient
{
    private readonly IYandexMusicConnection _connection;

    /// <summary>Initializes a new children's section endpoint over the shared connection.</summary>
    /// <param name="connection">The request engine.</param>
    public ChildrenLandingClient(IYandexMusicConnection connection)
    {
        _connection = connection;
    }

    /// <inheritdoc />
    public Task<Catalogue?> GetCatalogueAsync(CancellationToken cancellationToken = default)
        => _connection.GetAsync<Catalogue>("/children-landing/catalogue", cancellationToken);

    /// <inheritdoc />
    public Task<Catalogue?> GetCategoryAsync(string categoryId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(categoryId);
        return _connection.GetAsync<Catalogue>(
            $"/children-landing/category/{Uri.EscapeDataString(categoryId)}",
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<EditorialAlbums?> GetEditorialAlbumsAsync(string categoryId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(categoryId);
        return _connection.GetAsync<EditorialAlbums>(
            $"/children-landing/editorial/album/{Uri.EscapeDataString(categoryId)}",
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<EditorialPlaylists?> GetEditorialPlaylistsAsync(string categoryId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(categoryId);
        return _connection.GetAsync<EditorialPlaylists>(
            $"/children-landing/editorial/playlist/{Uri.EscapeDataString(categoryId)}",
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<LandingItems?> GetLikedAlbumsAsync(int page = 0, int pageSize = 20, CancellationToken cancellationToken = default)
        => GetLikedPageAsync("/landing-blocks/collection/kids/albums-liked", page, pageSize, cancellationToken);

    /// <inheritdoc />
    public Task<LandingItems?> GetLikedPlaylistsAsync(int page = 0, int pageSize = 20, CancellationToken cancellationToken = default)
        => GetLikedPageAsync("/landing-blocks/collection/kids/playlists-liked", page, pageSize, cancellationToken);

    /// <inheritdoc />
    public Task<LandingItems?> GetLikedTracksAsync(int page = 0, int pageSize = 20, CancellationToken cancellationToken = default)
        => GetLikedPageAsync("/landing-blocks/collection/kids/tracks-liked", page, pageSize, cancellationToken);

    /// <inheritdoc />
    public Task<CategoryAlbums?> GetCategoryAlbumsAsync(string categoryId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(categoryId);
        return _connection.GetAsync<CategoryAlbums>(
            $"/children-landing/category/{Uri.EscapeDataString(categoryId)}/albums",
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<EditorialAlbums?> GetCompilationAsync(string compilationId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(compilationId);
        return _connection.GetAsync<EditorialAlbums>(
            $"/children-landing/compilations/{Uri.EscapeDataString(compilationId)}",
            cancellationToken);
    }

    private Task<LandingItems?> GetLikedPageAsync(string path, int page, int pageSize, CancellationToken cancellationToken)
    {
        var p = page.ToString(CultureInfo.InvariantCulture);
        var size = pageSize.ToString(CultureInfo.InvariantCulture);
        return _connection.GetAsync<LandingItems>($"{path}?page={p}&pageSize={size}", cancellationToken);
    }
}
