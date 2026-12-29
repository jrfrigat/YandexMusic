using System.Globalization;
using System.Text.Json;
using YandexMusic.Http;
using YandexMusic.Models.Search;
using YandexMusic.Serialization;

namespace YandexMusic.Endpoints;

/// <summary>The default <see cref="ISearchClient"/> implementation.</summary>
internal sealed class SearchClient : ISearchClient
{
    private static readonly string[] SearchMixedTypes =
    [
        "album", "artist", "playlist", "track", "ugc_track", "wave", "podcast", "podcast_episode", "clip", "concert",
    ];

    private static readonly string[] SearchHistoryTypes =
    [
        "artist", "album", "track", "playlist", "wave", "podcast", "podcast_episode",
    ];

    private readonly IYandexMusicConnection _connection;

    /// <summary>Initializes a new search endpoint over the shared connection.</summary>
    /// <param name="connection">The request engine.</param>
    public SearchClient(IYandexMusicConnection connection)
    {
        _connection = connection;
    }

    /// <inheritdoc />
    public Task<SearchResult?> SearchAsync(
        string text,
        SearchType type = SearchType.All,
        int page = 0,
        bool correctMisspells = true,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);

        var nocorrect = correctMisspells ? "false" : "true";
        var pageValue = page.ToString(CultureInfo.InvariantCulture);
        var url = $"/search?text={Uri.EscapeDataString(text)}&type={ToParameter(type)}&page={pageValue}&nocorrect={nocorrect}";
        return _connection.GetAsync<SearchResult>(url, cancellationToken);
    }

    /// <inheritdoc />
    public Task<SearchSuggestions?> SuggestAsync(string part, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(part);
        return _connection.GetAsync<SearchSuggestions>($"/search/suggest?part={Uri.EscapeDataString(part)}", cancellationToken);
    }

    /// <inheritdoc />
    public Task<SearchMixed?> SearchInstantMixedAsync(
        string text,
        IEnumerable<string>? types = null,
        string? filter = null,
        int page = 0,
        int pageSize = 36,
        bool correctMisspells = true,
        bool withBestResults = true,
        bool withLikesCount = true,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);

        var typeList = types?.Where(t => !string.IsNullOrWhiteSpace(t)).ToList();
        if (typeList is not { Count: > 0 })
        {
            typeList = [.. SearchMixedTypes];
        }

        var url =
            $"/search/instant/mixed?text={Uri.EscapeDataString(text)}" +
            $"&type={Uri.EscapeDataString(string.Join(',', typeList))}" +
            $"&page={page.ToString(CultureInfo.InvariantCulture)}" +
            $"&pageSize={pageSize.ToString(CultureInfo.InvariantCulture)}" +
            $"&nocorrect={(correctMisspells ? "false" : "true")}" +
            $"&withBestResults={Lower(withBestResults)}" +
            $"&withLikesCount={Lower(withLikesCount)}";
        if (!string.IsNullOrEmpty(filter))
        {
            url += $"&filter={Uri.EscapeDataString(filter)}";
        }

        return _connection.GetAsync<SearchMixed>(url, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> SendSearchFeedbackAsync(SearchFeedback feedback, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(feedback);

        var now = JsonBody.FormatTimestamp(DateTimeOffset.UtcNow);
        var element = JsonSerializer.SerializeToElement(feedback, YandexMusicJson.TypeInfo<SearchFeedback>());
        using var content = JsonBody.FromObject(writer =>
            WriteObjectContent(writer, element, ("timestamp", now), ("clientNow", now)));

        _ = await _connection
            .PostAsync<JsonElement>("/search/feedback", content, cancellationToken)
            .ConfigureAwait(false);
        return true;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SearchMixedItem>> GetSearchHistoryAsync(
        string userId,
        IEnumerable<string>? types = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        var typeList = types?.Where(t => !string.IsNullOrWhiteSpace(t)).ToList();
        if (typeList is not { Count: > 0 })
        {
            typeList = [.. SearchHistoryTypes];
        }

        var url =
            $"/users/{Uri.EscapeDataString(userId)}/search-history?supportedTypes={Uri.EscapeDataString(string.Join(',', typeList))}";
        var items = await _connection
            .GetAsync<List<SearchMixedItem>>(url, cancellationToken)
            .ConfigureAwait(false);
        return items ?? (IReadOnlyList<SearchMixedItem>)[];
    }

    /// <inheritdoc />
    public async Task<bool> ClearSearchHistoryAsync(string userId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        _ = await _connection
            .GetAsync<JsonElement>($"/users/{Uri.EscapeDataString(userId)}/search-history/clear", cancellationToken)
            .ConfigureAwait(false);
        return true;
    }

    /// <inheritdoc />
    public Task<bool> SendQ2vSuggestionsFeedbackAsync(Q2vSuggestionFeedback feedback, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(feedback);
        return SendQ2vSuggestionsFeedbackAsync([feedback], cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> SendQ2vSuggestionsFeedbackAsync(IEnumerable<Q2vSuggestionFeedback> events, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(events);
        var items = events.ToList();
        foreach (var item in items)
        {
            ArgumentNullException.ThrowIfNull(item);
        }

        var now = JsonBody.FormatTimestamp(DateTimeOffset.UtcNow);
        using var content = JsonBody.FromObject(writer =>
        {
            writer.WritePropertyName("events");
            writer.WriteStartArray();
            foreach (var item in items)
            {
                var element = JsonSerializer.SerializeToElement(item, YandexMusicJson.TypeInfo<Q2vSuggestionFeedback>());
                WriteObjectWithDefaults(writer, element, ("timestamp", now));
            }

            writer.WriteEndArray();
        });

        _ = await _connection
            .PostAsync<JsonElement>("/search/suggestions/q2v/feedback", content, cancellationToken)
            .ConfigureAwait(false);
        return true;
    }

    /// <inheritdoc />
    public Task<PlaylistSearchTracks?> PlaylistSearchTracksAsync(
        string userId,
        string kind,
        string text,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentException.ThrowIfNullOrWhiteSpace(kind);
        ArgumentException.ThrowIfNullOrWhiteSpace(text);

        var url =
            $"/search-playlist/{Uri.EscapeDataString(userId)}/{Uri.EscapeDataString(kind)}?part={Uri.EscapeDataString(text)}";
        return _connection.GetAsync<PlaylistSearchTracks>(url, cancellationToken);
    }

    private static string Lower(bool value) => value ? "true" : "false";

    private static void WriteObjectWithDefaults(Utf8JsonWriter writer, JsonElement element, params (string Name, string Value)[] defaults)
    {
        writer.WriteStartObject();
        WriteObjectContent(writer, element, defaults);
        writer.WriteEndObject();
    }

    private static void WriteObjectContent(Utf8JsonWriter writer, JsonElement element, params (string Name, string Value)[] defaults)
    {
        foreach (var (name, value) in defaults)
        {
            if (!element.TryGetProperty(name, out _))
            {
                writer.WriteString(name, value);
            }
        }

        foreach (var property in element.EnumerateObject())
        {
            property.WriteTo(writer);
        }
    }

    private static string ToParameter(SearchType type) => type switch
    {
        SearchType.All => "all",
        SearchType.Track => "track",
        SearchType.Album => "album",
        SearchType.Artist => "artist",
        SearchType.Playlist => "playlist",
        SearchType.Podcast => "podcast",
        SearchType.PodcastEpisode => "podcast_episode",
        SearchType.Video => "video",
        SearchType.User => "user",
        _ => "all",
    };
}
