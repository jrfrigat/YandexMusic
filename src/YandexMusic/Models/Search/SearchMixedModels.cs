using System.Text.Json.Serialization;
using YandexMusic.Models.Albums;
using YandexMusic.Models.Artists;
using YandexMusic.Models.Concerts;
using YandexMusic.Models.Playlists;
using YandexMusic.Models.Tracks;
using YandexMusic.Serialization;

namespace YandexMusic.Models.Search;

/// <summary>The answer of the mixed instant-search endpoint: ranked items, best results and filters.</summary>
public sealed class SearchMixed
{
    /// <summary>The identifier of this search request, used for feedback.</summary>
    public string? SearchRequestId { get; init; }

    /// <summary>The query text the results correspond to.</summary>
    public string? Text { get; init; }

    /// <summary>The mixed results in display order.</summary>
    public IReadOnlyList<SearchMixedItem>? Results { get; init; }

    /// <summary>The best results of each kind, when requested.</summary>
    public IReadOnlyList<SearchMixedItem>? BestResults { get; init; }

    /// <summary>The filters applicable to the query.</summary>
    public IReadOnlyList<SearchFilter>? Filters { get; init; }

    /// <summary>Whether this is the last page.</summary>
    public bool? LastPage { get; init; }

    /// <summary>The number of results per page.</summary>
    public int? PerPage { get; init; }

    /// <summary>Whether the query was automatically corrected for a misspelling.</summary>
    public bool? MisspellCorrected { get; init; }

    /// <summary>The corrected query text, when corrected.</summary>
    public string? MisspellResult { get; init; }

    /// <summary>The original query text, when corrected.</summary>
    public string? MisspellOriginal { get; init; }

    /// <summary>The response type label.</summary>
    public string? ResponseType { get; init; }
}

/// <summary>
/// One mixed search result. The <see cref="Type"/> says which of the typed properties is populated;
/// multiple properties may be present at once for compound entries.
/// </summary>
public sealed class SearchMixedItem
{
    /// <summary>The kind of the item, for example <c>track</c>, <c>album</c>, <c>wave</c> or <c>clip</c>.</summary>
    public string? Type { get; init; }

    /// <summary>The track, when the item is a track or an episode.</summary>
    public Track? Track { get; init; }

    /// <summary>The album, when the item is an album.</summary>
    public Album? Album { get; init; }

    /// <summary>The artist, when the item is an artist.</summary>
    public Artist? Artist { get; init; }

    /// <summary>The playlist, when the item is a playlist.</summary>
    public Playlist? Playlist { get; init; }

    /// <summary>The clip, when the item is a clip.</summary>
    public Clip? Clip { get; init; }

    /// <summary>The podcast (modelled as an album), when the item is a podcast.</summary>
    public Album? Podcast { get; init; }

    /// <summary>The podcast episode (modelled as a track), when the item is a podcast episode.</summary>
    public Track? PodcastEpisode { get; init; }

    /// <summary>The concert payload, when the item is a concert.</summary>
    public ConcertFeedItemData? Concert { get; init; }

    /// <summary>The wave, when the item is a wave.</summary>
    public SearchWave? Wave { get; init; }

    /// <summary>The best-result track, when a best result.</summary>
    public Track? BestResultTrack { get; init; }

    /// <summary>The best-result album, when a best result.</summary>
    public SearchBestAlbum? BestResultAlbum { get; init; }

    /// <summary>The best-result recent release, when a best result.</summary>
    public SearchBestAlbum? BestResultRecentRelease { get; init; }

    /// <summary>The best-result artist info, when a best result.</summary>
    public ArtistInfo? BestResultArtist { get; init; }

    /// <summary>The best-result related artists, when a best result.</summary>
    public SearchBestArtists? BestResultArtistsRelated { get; init; }

    /// <summary>The best-result playlist, when a best result.</summary>
    public SearchBestPlaylist? BestResultPlaylist { get; init; }

    /// <summary>The best-result clip, when a best result.</summary>
    public Clip? BestResultClip { get; init; }

    /// <summary>The best-result concert, when a best result.</summary>
    public Concert? BestResultConcert { get; init; }

    /// <summary>The best-result upcoming album, when a best result.</summary>
    public UpcomingAlbum? BestResultUpcoming { get; init; }

    /// <summary>The best-result releases block, when a best result.</summary>
    public SearchBestReleases? BestResultReleases { get; init; }

    /// <summary>The best-result overview block, when a best result.</summary>
    public SearchBestOverview? BestResultOverview { get; init; }

    /// <summary>The best-result wave, when a best result.</summary>
    public SearchBestWave? BestResultWave { get; init; }

    /// <summary>The best-result podcast, when a best result.</summary>
    public SearchBestAlbum? BestResultPodcast { get; init; }

    /// <summary>The best-result podcast episode, when a best result.</summary>
    public Track? BestResultPodcastEpisode { get; init; }

    /// <summary>The best-result audiobook chapter, when a best result.</summary>
    public Track? BestResultBookChapter { get; init; }

    /// <summary>The best-result non-music entity, when a best result.</summary>
    public SearchBestAlbum? BestResultNonMusic { get; init; }
}

/// <summary>A filter that narrows mixed search results.</summary>
public sealed class SearchFilter
{
    /// <summary>The filter identifier.</summary>
    public string? Id { get; init; }

    /// <summary>The filter display name.</summary>
    public string? DisplayName { get; init; }
}

/// <summary>A best-result album block in mixed search.</summary>
public sealed class SearchBestAlbum
{
    /// <summary>The album.</summary>
    public Album? Album { get; init; }

    /// <summary>The artists credited on the album.</summary>
    public IReadOnlyList<Artist>? Artists { get; init; }

    /// <summary>The trailer availability, when present.</summary>
    public AlbumTrailerStatus? Trailer { get; init; }

    /// <summary>The number of likes, when reported.</summary>
    public int? LikesCount { get; init; }

    /// <summary>The release date string, when reported.</summary>
    public string? ReleaseDate { get; init; }

    /// <summary>The release year, when reported (may arrive as a number or a string).</summary>
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? ReleaseYear { get; init; }
}

/// <summary>A block of artists related to the query in mixed search.</summary>
public sealed class SearchBestArtists
{
    /// <summary>The block title.</summary>
    public string? Title { get; init; }

    /// <summary>The artists.</summary>
    public IReadOnlyList<Artist>? Artists { get; init; }
}

/// <summary>An overview text block in mixed search results.</summary>
public sealed class SearchBestOverview
{
    /// <summary>The block title.</summary>
    public string? Title { get; init; }

    /// <summary>The message text.</summary>
    public string? Message { get; init; }

    /// <summary>Whether the message is expandable.</summary>
    public bool? Expandable { get; init; }

    /// <summary>The number of visibly shown lines.</summary>
    public int? VisibleLines { get; init; }
}

/// <summary>A best-result playlist block in mixed search.</summary>
public sealed class SearchBestPlaylist
{
    /// <summary>The playlist.</summary>
    public Playlist? Playlist { get; init; }

    /// <summary>The generated playlist type, when present.</summary>
    public string? GeneratedPlaylistType { get; init; }

    /// <summary>The number of likes, when reported.</summary>
    public int? LikesCount { get; init; }

    /// <summary>The number of tracks, when reported.</summary>
    public int? TrackCount { get; init; }

    /// <summary>The playlist trailer availability, when present.</summary>
    public PlaylistAvailability? Trailer { get; init; }

    /// <summary>Whether the playlist is content for children, when reported.</summary>
    public bool? ChildContent { get; init; }
}

/// <summary>A best-result block of recent releases in mixed search.</summary>
public sealed class SearchBestReleases
{
    /// <summary>The releases.</summary>
    public IReadOnlyList<SearchBestAlbum>? Releases { get; init; }

    /// <summary>Whether there are recent releases.</summary>
    public bool? HasRecentReleases { get; init; }

    /// <summary>The top tracks of the releases.</summary>
    public IReadOnlyList<Track>? TopTracks { get; init; }
}

/// <summary>A search result action feedback event sent to the search feedback endpoint.</summary>
public sealed class SearchFeedback
{
    /// <summary>The search request identifier.</summary>
    public string SearchRequestId { get; init; } = string.Empty;

    /// <summary>The query text, when reported.</summary>
    public string? Query { get; init; }

    /// <summary>The clicked entity identifier.</summary>
    public string? EntityId { get; init; }

    /// <summary>The kind of click.</summary>
    public string? ClickType { get; init; }

    /// <summary>The event time in ISO 8601 form. When omitted the request uses the current time.</summary>
    public string? Timestamp { get; init; }

    /// <summary>The client time in ISO 8601 form. When omitted the request uses the current time.</summary>
    public string? ClientNow { get; init; }

    /// <summary>The result page number.</summary>
    public int? Page { get; init; }

    /// <summary>The result position on the page.</summary>
    public int? Position { get; init; }

    /// <summary>The absolute result position.</summary>
    public int? AbsolutePosition { get; init; }

    /// <summary>The block type.</summary>
    public string? BlockType { get; init; }

    /// <summary>The block position.</summary>
    public int? BlockPosition { get; init; }

    /// <summary>The absolute block position.</summary>
    public int? AbsoluteBlockPosition { get; init; }

    /// <summary>The client search context.</summary>
    public string? ClientSearchContext { get; init; }

    /// <summary>The search type.</summary>
    public string? SearchType { get; init; }

    /// <summary>The corrected query text, when present.</summary>
    public string? CorrectedQuery { get; init; }
}

/// <summary>A query-to-wave suggestion feedback event sent to the suggestions feedback endpoint.</summary>
public sealed class Q2vSuggestionFeedback
{
    /// <summary>The event type.</summary>
    public string Type { get; init; } = string.Empty;

    /// <summary>The query the suggestion belongs to.</summary>
    public string Query { get; init; } = string.Empty;

    /// <summary>The identifier of the suggestions request.</summary>
    public string SuggestionsRequestId { get; init; } = string.Empty;

    /// <summary>The position of the suggestion in the list.</summary>
    public int Position { get; init; }

    /// <summary>The event time in ISO 8601 form. When omitted the request uses the current time.</summary>
    public string? Timestamp { get; init; }
}

/// <summary>A single query suggestion.</summary>
public sealed class Q2vSuggestion
{
    /// <summary>The suggested query text.</summary>
    public string? Query { get; init; }
}

/// <summary>A batch of query suggestions with the request identifier they belong to.</summary>
public sealed class Q2vSuggestions
{
    /// <summary>The suggestions request identifier.</summary>
    public string? SuggestionsRequestId { get; init; }

    /// <summary>The suggested queries.</summary>
    public IReadOnlyList<Q2vSuggestion>? Items { get; init; }
}

/// <summary>The tracks matching a search within one playlist.</summary>
public sealed class PlaylistSearchTracks
{
    /// <summary>The identifiers of the playlist tracks that matched.</summary>
    public IReadOnlyList<string>? PlaylistTrackIds { get; init; }

    /// <summary>The identifiers of suggested tracks.</summary>
    public IReadOnlyList<string>? SuggestedTrackIds { get; init; }
}
