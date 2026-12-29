using System.Globalization;
using YandexMusic.Http;
using YandexMusic.Models.Catalogue;

namespace YandexMusic.Endpoints;

/// <summary>The default <see cref="INonMusicClient"/> implementation.</summary>
internal sealed class NonMusicClient : INonMusicClient
{
    private readonly IYandexMusicConnection _connection;

    /// <summary>Initializes a new non-music endpoint over the shared connection.</summary>
    /// <param name="connection">The request engine.</param>
    public NonMusicClient(IYandexMusicConnection connection)
    {
        _connection = connection;
    }

    /// <inheritdoc />
    public Task<Catalogue?> GetCatalogueAsync(CancellationToken cancellationToken = default)
        => _connection.GetAsync<Catalogue>("/non-music/catalogue", cancellationToken);

    /// <inheritdoc />
    public Task<Catalogue?> GetCategoryAsync(string categoryId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(categoryId);
        return _connection.GetAsync<Catalogue>(
            $"/non-music/category/{Uri.EscapeDataString(categoryId)}",
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<CategoryAlbums?> GetCategoryAlbumsAsync(string categoryId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(categoryId);
        return _connection.GetAsync<CategoryAlbums>(
            $"/non-music/category/{Uri.EscapeDataString(categoryId)}/albums",
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<EditorialAlbums?> GetEditorialAlbumsAsync(string categoryId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(categoryId);
        return _connection.GetAsync<EditorialAlbums>(
            $"/non-music/editorial/album/{Uri.EscapeDataString(categoryId)}",
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<EditorialPlaylists?> GetEditorialPlaylistsAsync(string categoryId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(categoryId);
        return _connection.GetAsync<EditorialPlaylists>(
            $"/non-music/editorial/playlist/{Uri.EscapeDataString(categoryId)}",
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<Bookshelf?> GetLikedAsync(int page = 0, int pageSize = 20, CancellationToken cancellationToken = default)
        => GetBookshelfPageAsync("/non-music/bookshelf/liked", page, pageSize, cancellationToken);

    /// <inheritdoc />
    public Task<Bookshelf?> GetRecentlyPlayedAsync(int page = 0, int pageSize = 20, CancellationToken cancellationToken = default)
        => GetBookshelfPageAsync("/non-music/bookshelf/recently-played", page, pageSize, cancellationToken);

    /// <inheritdoc />
    public Task<NewEpisodes?> GetNewEpisodesAsync(CancellationToken cancellationToken = default)
        => _connection.GetAsync<NewEpisodes>("/non-music/new-episodes", cancellationToken);

    /// <inheritdoc />
    public Task<AlbumChart?> GetPodcastsChartAsync(CancellationToken cancellationToken = default)
        => _connection.GetAsync<AlbumChart>("/chart/podcasts", cancellationToken);

    /// <inheritdoc />
    public Task<AlbumChart?> GetPodcastsChartCategoryAsync(string categoryId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(categoryId);
        return _connection.GetAsync<AlbumChart>(
            $"/chart/podcasts/category/{Uri.EscapeDataString(categoryId)}",
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<BookshelfOverview?> GetBookshelfAsync(CancellationToken cancellationToken = default)
        => _connection.GetAsync<BookshelfOverview>("/non-music/bookshelf", cancellationToken);

    /// <inheritdoc />
    public Task<ContinueListen?> GetContinueListenAsync(string type = "ALL", CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(type);
        return _connection.GetAsync<ContinueListen>(
            $"/landing-blocks/non-music/continue-listen?type={Uri.EscapeDataString(type)}",
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<EditorialAlbums?> GetCompilationAsync(string compilationId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(compilationId);
        return _connection.GetAsync<EditorialAlbums>(
            $"/non-music/compilations/{Uri.EscapeDataString(compilationId)}",
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<NonMusicAbout?> GetBookAboutAsync(string albumId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(albumId);
        return _connection.GetAsync<NonMusicAbout>(
            $"/non-music/blocks/books/{Uri.EscapeDataString(albumId)}/about",
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<NonMusicAbout?> GetPodcastAboutAsync(string albumId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(albumId);
        return _connection.GetAsync<NonMusicAbout>(
            $"/non-music/blocks/podcasts/{Uri.EscapeDataString(albumId)}/about",
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<NonMusicEpisodeAbout?> GetEpisodeAboutAsync(string trackId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(trackId);
        return _connection.GetAsync<NonMusicEpisodeAbout>(
            $"/non-music/blocks/podcasts/episodes/{Uri.EscapeDataString(trackId)}/about",
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<AlbumChart?> GetAlbumsChartAsync(CancellationToken cancellationToken = default)
        => _connection.GetAsync<AlbumChart>("/chart/albums", cancellationToken);

    private Task<Bookshelf?> GetBookshelfPageAsync(string path, int page, int pageSize, CancellationToken cancellationToken)
    {
        var p = page.ToString(CultureInfo.InvariantCulture);
        var size = pageSize.ToString(CultureInfo.InvariantCulture);
        return _connection.GetAsync<Bookshelf>($"{path}?page={p}&pageSize={size}", cancellationToken);
    }
}
