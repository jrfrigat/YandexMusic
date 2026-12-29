using YandexMusic.Models.Search;

namespace YandexMusic.Endpoints;

/// <summary>Endpoints for searching the catalogue.</summary>
public interface ISearchClient
{
    /// <summary>Searches the catalogue.</summary>
    /// <param name="text">The query text.</param>
    /// <param name="type">The category to restrict the search to. Defaults to <see cref="SearchType.All"/>.</param>
    /// <param name="page">The zero-based result page.</param>
    /// <param name="correctMisspells">
    /// Whether the API may automatically correct a misspelled query. Defaults to <see langword="true"/>.
    /// </param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The search result, or <see langword="null"/> if the API returned nothing.</returns>
    Task<SearchResult?> SearchAsync(
        string text,
        SearchType type = SearchType.All,
        int page = 0,
        bool correctMisspells = true,
        CancellationToken cancellationToken = default);

    /// <summary>Gets autocomplete suggestions for a partial query.</summary>
    /// <param name="part">The partial query text.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The suggestions, or <see langword="null"/> if the API returned nothing.</returns>
    Task<SearchSuggestions?> SuggestAsync(string part, CancellationToken cancellationToken = default);

    /// <summary>Searches with mixed results: ranked items of several kinds, best results and filters.</summary>
    /// <param name="text">The query text.</param>
    /// <param name="types">
    /// The object kinds to search. Defaults to albums, artists, playlists, tracks, user tracks, waves,
    /// podcasts, podcast episodes, clips and concerts.
    /// </param>
    /// <param name="filter">A result filter such as <c>top</c>, <c>track</c>, <c>album</c> or <c>podcast</c>, when specified.</param>
    /// <param name="page">The zero-based result page.</param>
    /// <param name="pageSize">The number of results per page.</param>
    /// <param name="correctMisspells">Whether the API may automatically correct a misspelled query.</param>
    /// <param name="withBestResults">Whether to include the best results per kind.</param>
    /// <param name="withLikesCount">Whether to include like counts.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The mixed search result, or <see langword="null"/> when unavailable.</returns>
    Task<SearchMixed?> SearchInstantMixedAsync(
        string text,
        IEnumerable<string>? types = null,
        string? filter = null,
        int page = 0,
        int pageSize = 36,
        bool correctMisspells = true,
        bool withBestResults = true,
        bool withLikesCount = true,
        CancellationToken cancellationToken = default);

    /// <summary>Reports a user action on a search result.</summary>
    /// <param name="feedback">The feedback event; its missing timestamps are filled with the current time.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns><see langword="true"/> when the request completed.</returns>
    Task<bool> SendSearchFeedbackAsync(SearchFeedback feedback, CancellationToken cancellationToken = default);

    /// <summary>Gets the user's search history: the entities they opened from search.</summary>
    /// <param name="userId">The owner's login or user identifier.</param>
    /// <param name="types">The object kinds to return. Defaults to artists, albums, tracks, playlists, waves, podcasts and episodes.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The search history items.</returns>
    Task<IReadOnlyList<SearchMixedItem>> GetSearchHistoryAsync(
        string userId,
        IEnumerable<string>? types = null,
        CancellationToken cancellationToken = default);

    /// <summary>Clears the user's search history permanently.</summary>
    /// <param name="userId">The owner's login or user identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns><see langword="true"/> when the request completed.</returns>
    Task<bool> ClearSearchHistoryAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>Reports impressions and clicks of query-to-wave suggestions.</summary>
    /// <param name="events">The suggestion feedback events; missing timestamps are filled with the current time.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns><see langword="true"/> when the request completed.</returns>
    Task<bool> SendQ2vSuggestionsFeedbackAsync(IEnumerable<Q2vSuggestionFeedback> events, CancellationToken cancellationToken = default);

    /// <summary>Reports a single impression or click of a query-to-wave suggestion.</summary>
    /// <param name="feedback">The suggestion feedback event; a missing timestamp is filled with the current time.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns><see langword="true"/> when the request completed.</returns>
    Task<bool> SendQ2vSuggestionsFeedbackAsync(Q2vSuggestionFeedback feedback, CancellationToken cancellationToken = default);

    /// <summary>Searches for tracks inside a playlist.</summary>
    /// <param name="userId">The playlist owner's login or user identifier.</param>
    /// <param name="kind">The playlist kind, unique per owner.</param>
    /// <param name="text">The query text.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The matching and suggested track identifiers, or <see langword="null"/> when unavailable.</returns>
    Task<PlaylistSearchTracks?> PlaylistSearchTracksAsync(
        string userId,
        string kind,
        string text,
        CancellationToken cancellationToken = default);
}
