using YandexMusic.Models;
using YandexMusic.Models.Landing;

namespace YandexMusic.Endpoints;

/// <summary>Endpoints for the personalized landing page, feed, charts, and curated lists.</summary>
public interface ILandingClient
{
    /// <summary>Gets the personalized feed, including smart playlists and the event timeline.</summary>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The feed, or <see langword="null"/> when unavailable.</returns>
    Task<Feed?> GetFeedAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets whether the current user has completed the onboarding wizard.</summary>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns><see langword="true"/> when the wizard has been completed.</returns>
    Task<bool> GetFeedWizardPassedAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets the landing page assembled from the requested blocks.</summary>
    /// <param name="blocks">The block names to include (for example <c>personalplaylists</c>, <c>chart</c>, <c>mixes</c>).</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The landing payload, or <see langword="null"/> when unavailable.</returns>
    Task<Landing?> GetAsync(IReadOnlyList<string> blocks, CancellationToken cancellationToken = default);

    /// <summary>Gets the chart for the optional territory option.</summary>
    /// <param name="chartOption">
    /// The optional territory postfix taken from a <see cref="ChartInfoMenuItem.Url"/> (for example
    /// <c>russia</c> or <c>world</c>). When <see langword="null"/> or empty, the default chart is returned.
    /// </param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The chart payload, or <see langword="null"/> when unavailable.</returns>
    Task<ChartInfo?> GetChartAsync(string? chartOption = null, CancellationToken cancellationToken = default);

    /// <summary>Gets the list of new album releases.</summary>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The new-releases list, or <see langword="null"/> when unavailable.</returns>
    Task<LandingList?> GetNewReleasesAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets the list of new playlists.</summary>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The new-playlists list, or <see langword="null"/> when unavailable.</returns>
    Task<LandingList?> GetNewPlaylistsAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets the list of featured podcasts.</summary>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The podcasts list, or <see langword="null"/> when unavailable.</returns>
    Task<LandingList?> GetPodcastsAsync(CancellationToken cancellationToken = default);

    /// <summary>Resolves a tag to its playlist references.</summary>
    /// <param name="tagId">The tag identifier, for example <c>belarus</c>.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The tag result, or <see langword="null"/> when unavailable.</returns>
    Task<TagResult?> GetTagAsync(string tagId, CancellationToken cancellationToken = default);

    /// <summary>Gets the contents of a landing block identified by its block id.</summary>
    /// <param name="blockId">The unique block identifier found in a landing skeleton.</param>
    /// <param name="page">The zero-based page index.</param>
    /// <param name="pageSize">The number of items per page.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The block contents, or <see langword="null"/> when the block is unavailable.</returns>
    Task<LandingItems?> GetBlockEntitiesAsync(string blockId, int page = 0, int pageSize = 20, CancellationToken cancellationToken = default);

    /// <summary>Gets the placeholder layout (skeleton) of a landing-style page.</summary>
    /// <param name="skeletonId">
    /// The skeleton identifier. Known values: <c>main</c>, <c>main_nologin</c>, <c>web_main</c>,
    /// <c>web_collection</c>, <c>non_music</c>, <c>kids</c>, <c>concerts</c>, <c>concert_page</c>,
    /// <c>artist_web</c>, <c>Search</c>.
    /// </param>
    /// <param name="showWizard">Whether the favorite-artists wizard block should be included, when specified.</param>
    /// <param name="locations">The display locations, when specified.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The page skeleton, or <see langword="null"/> when unavailable.</returns>
    Task<Skeleton?> GetSkeletonAsync(string skeletonId = "main", bool? showWizard = null, string? locations = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the content of a skeleton block by its source. The concrete model depends on the payload
    /// shape and is exposed through <see cref="SkeletonBlockContent.Content"/>; unknown shapes keep
    /// the raw payload in a <see cref="SkeletonUnknownBlock"/>.
    /// </summary>
    /// <param name="source">The block source taken from a skeleton block's data.</param>
    /// <param name="count">The desired number of items, when supported by the block.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The resolved block content, or <see langword="null"/> when the response is empty.</returns>
    /// <exception cref="ArgumentException">The source URI is not a path relative to the API base URL.</exception>
    Task<SkeletonBlockContent?> GetSkeletonBlockAsync(SkeletonSource source, int? count = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the content of a skeleton block by its source URI. The concrete model depends on the
    /// payload shape and is exposed through <see cref="SkeletonBlockContent.Content"/>; unknown
    /// shapes keep the raw payload in a <see cref="SkeletonUnknownBlock"/>.
    /// </summary>
    /// <param name="uri">The source URI relative to the API base URL (for example <c>/landing-blocks/recently-played</c>).</param>
    /// <param name="count">The desired number of items, when supported by the block.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The resolved block content, or <see langword="null"/> when the response is empty.</returns>
    /// <exception cref="ArgumentException">The URI is not a path relative to the API base URL.</exception>
    Task<SkeletonBlockContent?> GetSkeletonBlockAsync(string uri, int? count = null, CancellationToken cancellationToken = default);

    /// <summary>Gets the special themed header of the landing page.</summary>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The header, or <see langword="null"/> when the API has no special header.</returns>
    Task<SpecialHeader?> GetSpecialHeaderAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets one batch of the infinite landing feed.</summary>
    /// <param name="batchNumber">The zero-based batch number.</param>
    /// <param name="landingType">The landing type, when specified.</param>
    /// <param name="supportedBlocks">The block kinds the client supports.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The feed batch, or <see langword="null"/> when unavailable.</returns>
    Task<InfiniteFeed?> GetInfiniteFeedAsync(int batchNumber = 0, string? landingType = null, string supportedBlocks = "generic", CancellationToken cancellationToken = default);

    /// <summary>Gets the popular items of one genre for a period.</summary>
    /// <param name="category">The category to rank. Known values: <c>albums</c>, <c>artists</c>, <c>tracks</c>.</param>
    /// <param name="genre">The genre identifier.</param>
    /// <param name="period">The ranking period. Known values: <c>week</c>, <c>month</c>.</param>
    /// <param name="page">The zero-based page index.</param>
    /// <param name="pageSize">The number of items per page.</param>
    /// <param name="popularTracksPerArtist">The number of popular tracks to attach to each artist, when specified.</param>
    /// <param name="chartRegion">The chart region (for example <c>russia</c>), when specified.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The ranked items, or <see langword="null"/> when unavailable.</returns>
    Task<TopByGenre?> GetTopByGenreAsync(
        string category,
        string genre,
        string period = "week",
        int page = 0,
        int pageSize = 20,
        int? popularTracksPerArtist = null,
        string? chartRegion = null,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a promotion surfaced in the personalized feed.</summary>
    /// <param name="promoId">The promotion identifier.</param>
    /// <param name="checkContent">Whether to check the availability of the promoted content, when specified.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The promotion, or <see langword="null"/> when unavailable.</returns>
    Task<FeedPromotion?> GetFeedPromotionAsync(string promoId, bool? checkContent = null, CancellationToken cancellationToken = default);

    /// <summary>Gets the genres offered by the favorite-artists wizard.</summary>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The wizard genres, or <see langword="null"/> when unavailable.</returns>
    Task<FeedWizardGenres?> GetFeedWizardGenresAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets the artists of a genre offered by the favorite-artists wizard.</summary>
    /// <param name="genre">The genre identifier.</param>
    /// <param name="countOfNewArtists">The number of new artists to suggest.</param>
    /// <param name="showedArtists">The identifiers of artists already shown, when known.</param>
    /// <param name="likedArtists">The identifiers of artists already liked, when known.</param>
    /// <param name="unlikedArtists">The identifiers of artists whose like was removed, when known.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The artist suggestions, or <see langword="null"/> when unavailable.</returns>
    Task<FeedWizardArtists?> GetFeedWizardArtistsAsync(
        string genre,
        int countOfNewArtists,
        IEnumerable<string>? showedArtists = null,
        IEnumerable<string>? likedArtists = null,
        IEnumerable<string>? unlikedArtists = null,
        CancellationToken cancellationToken = default);

    /// <summary>Finishes the favorite-artists wizard for a genre.</summary>
    /// <param name="genre">The genre identifier.</param>
    /// <param name="likedArtists">The identifiers of the artists selected as liked.</param>
    /// <param name="unlikedArtists">The identifiers of artists whose like was removed, when known.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns><see langword="true"/> when the request completed without an error.</returns>
    Task<bool> FinishFeedWizardAsync(
        string genre,
        IEnumerable<string> likedArtists,
        IEnumerable<string>? unlikedArtists = null,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the listener's top artists for the last month.</summary>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The top artists, or <see langword="null"/> when unavailable.</returns>
    Task<PersonalTopArtists?> GetPersonalTopArtistsAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets the contents of a metatag block.</summary>
    /// <param name="metatagId">
    /// The metatag identifier or tag (for example <c>rock</c>); micro-genre block types require a micro-genre.
    /// </param>
    /// <param name="blockType">
    /// The block type. Known values: <c>meta_tag_new_albums</c>, <c>meta_tag_popular_playlists</c>,
    /// <c>meta_tag_popular_artists</c>, <c>micro_genre_albums</c>, <c>micro_genre_top_artists</c>.
    /// </param>
    /// <param name="page">The zero-based page index; the server may ignore it.</param>
    /// <param name="pageSize">The number of items per page; the server may ignore it.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The block contents, or <see langword="null"/> when unavailable.</returns>
    Task<LandingItems?> GetTagBlockEntitiesAsync(string metatagId, string blockType, int page = 0, int pageSize = 20, CancellationToken cancellationToken = default);

    /// <summary>Gets the preview of a landing promotion.</summary>
    /// <param name="promoId">The promotion identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The promotion preview, or <see langword="null"/> when unavailable.</returns>
    Task<PromotionPreview?> GetPromoPreviewAsync(string promoId, CancellationToken cancellationToken = default);

    /// <summary>Gets the invitation block that asks the listener to choose favorite artists.</summary>
    /// <param name="artistIds">The identifiers of the artists to show.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The invitation block, or <see langword="null"/> when unavailable.</returns>
    Task<FeedWizardEntryBlock?> GetFeedWizardEntryBlockAsync(IEnumerable<string> artistIds, CancellationToken cancellationToken = default);

    /// <summary>Marks a playlist from the feed as seen.</summary>
    /// <param name="playlistId">The playlist identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns><see langword="true"/> when the request completed without an error.</returns>
    Task<bool> MarkFeedPlaylistSeenAsync(string playlistId, CancellationToken cancellationToken = default);
}
