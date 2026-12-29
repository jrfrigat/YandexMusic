using System.Text.Json;
using YandexMusic.Endpoints;
using YandexMusic.Http;
using YandexMusic.Models.Search;
using YandexMusic.Serialization;
using YandexMusic.Tests.Infrastructure;
using Xunit;

namespace YandexMusic.Tests;

/// <summary>Verifies mixed instant search, feedback, history and in-playlist search endpoints.</summary>
public sealed class SearchExtrasTests
{
    [Fact]
    public async Task InstantMixed_SendsDefaultsAndFilter()
    {
        var connection = new RecordingConnection();
        var client = new SearchClient(connection);

        await client.SearchInstantMixedAsync("rock");
        Assert.Equal(HttpMethod.Get, connection.Method);
        Assert.StartsWith("/search/instant/mixed?text=rock&type=album%2Cartist%2Cplaylist%2Ctrack%2Cugc_track%2Cwave%2Cpodcast%2Cpodcast_episode%2Cclip%2Cconcert", connection.Url);
        Assert.Contains("&page=0&pageSize=36&nocorrect=false&withBestResults=true&withLikesCount=true", connection.Url);
        Assert.DoesNotContain("filter=", connection.Url);

        await client.SearchInstantMixedAsync("rock", ["track", "clip"], "top", page: 2, pageSize: 10, correctMisspells: false, withBestResults: false, withLikesCount: false);
        Assert.Equal(
            "/search/instant/mixed?text=rock&type=track%2Cclip&page=2&pageSize=10&nocorrect=true&withBestResults=false&withLikesCount=false&filter=top",
            connection.Url);
    }

    [Fact]
    public async Task SearchFeedback_FillsDefaultsAndKeepsExplicitTimestamps()
    {
        var connection = new RecordingConnection();
        var client = new SearchClient(connection);

        await client.SendSearchFeedbackAsync(new SearchFeedback { SearchRequestId = "req-1", Query = "rock", ClickType = "click" });

        Assert.Equal(HttpMethod.Post, connection.Method);
        Assert.Equal("/search/feedback", connection.Url);
        using (var body = JsonDocument.Parse(connection.Body!))
        {
            var root = body.RootElement;
            Assert.Equal("req-1", root.GetProperty("searchRequestId").GetString());
            Assert.Equal("rock", root.GetProperty("query").GetString());
            Assert.Equal("click", root.GetProperty("clickType").GetString());
            Assert.EndsWith("Z", root.GetProperty("timestamp").GetString());
            Assert.EndsWith("Z", root.GetProperty("clientNow").GetString());
            Assert.False(root.TryGetProperty("page", out _));
        }

        await client.SendSearchFeedbackAsync(new SearchFeedback
        {
            SearchRequestId = "req-2",
            Timestamp = "2024-01-01T00:00:00.000Z",
            ClientNow = "2024-01-01T00:00:01.000Z",
        });
        using (var body = JsonDocument.Parse(connection.Body!))
        {
            Assert.Equal("2024-01-01T00:00:00.000Z", body.RootElement.GetProperty("timestamp").GetString());
            Assert.Equal("2024-01-01T00:00:01.000Z", body.RootElement.GetProperty("clientNow").GetString());
        }
    }

    [Fact]
    public async Task SearchHistory_UsesDefaultAndCustomTypesAndClearUsesGet()
    {
        var connection = new RecordingConnection { NextResult = new List<SearchMixedItem>() };
        var client = new SearchClient(connection);

        var items = await client.GetSearchHistoryAsync("user");
        Assert.Empty(items);
        Assert.Equal(
            "/users/user/search-history?supportedTypes=artist%2Calbum%2Ctrack%2Cplaylist%2Cwave%2Cpodcast%2Cpodcast_episode",
            connection.Url);

        await client.GetSearchHistoryAsync("user", ["track"]);
        Assert.Equal("/users/user/search-history?supportedTypes=track", connection.Url);

        connection.NextResult = null;
        Assert.True(await client.ClearSearchHistoryAsync("user"));
        Assert.Equal(HttpMethod.Get, connection.Method);
        Assert.Equal("/users/user/search-history/clear", connection.Url);
    }

    [Fact]
    public async Task Q2vFeedback_FillsTimestampAndSerializesEvents()
    {
        var connection = new RecordingConnection();
        var client = new SearchClient(connection);

        await client.SendQ2vSuggestionsFeedbackAsync(new Q2vSuggestionFeedback
        {
            Type = "show",
            Query = "rock",
            SuggestionsRequestId = "r1",
            Position = 2,
        });

        Assert.Equal(HttpMethod.Post, connection.Method);
        Assert.Equal("/search/suggestions/q2v/feedback", connection.Url);
        using var body = JsonDocument.Parse(connection.Body!);
        var item = body.RootElement.GetProperty("events")[0];
        Assert.Equal("show", item.GetProperty("type").GetString());
        Assert.Equal("rock", item.GetProperty("query").GetString());
        Assert.Equal("r1", item.GetProperty("suggestionsRequestId").GetString());
        Assert.Equal(2, item.GetProperty("position").GetInt32());
        Assert.EndsWith("Z", item.GetProperty("timestamp").GetString());
    }

    [Fact]
    public async Task PlaylistSearchTracks_UsesSearchPlaylistPath()
    {
        var connection = new RecordingConnection();
        var result = await new SearchClient(connection).PlaylistSearchTracksAsync("user", "5", "rock");

        Assert.Null(result);
        Assert.Equal(HttpMethod.Get, connection.Method);
        Assert.Equal("/search-playlist/user/5?part=rock", connection.Url);
    }

    [Fact]
    public void Models_Deserialize()
    {
        const string mixedJson =
            """
            { "result": {
              "searchRequestId": "r1", "text": "rock",
              "results": [
                { "type": "track", "track": { "id": "1", "title": "T" } },
                { "type": "wave", "wave": { "id": { "type": "genre", "tag": "rock" }, "title": "Rock wave", "seeds": ["genre:rock"] } }
              ],
              "bestResults": [ { "bestResultWave": { "title": "Best", "colors": { "average": "#fff", "waveText": "#000" } } } ],
              "filters": [ { "id": "top", "displayName": "Top" } ],
              "lastPage": true, "perPage": 36, "misspellCorrected": false
            } }
            """;
        var mixed = JsonSerializer.Deserialize(mixedJson, YandexMusicJson.TypeInfo<ApiResponse<SearchMixed>>())!.Result!;
        Assert.Equal("1", mixed.Results![0].Track!.Id);
        Assert.Equal("Rock wave", mixed.Results[1].Wave!.Title);
        Assert.Equal("genre", mixed.Results[1].Wave!.Id!.Type);
        Assert.Equal("#fff", mixed.BestResults![0].BestResultWave!.Colors!.Average);
        Assert.Equal("top", mixed.Filters![0].Id);
        Assert.True(mixed.LastPage);

        const string playlistSearchJson =
            """
            { "result": { "playlistTrackIds": ["1", "2"], "suggestedTrackIds": ["3"] } }
            """;
        var playlistSearch = JsonSerializer.Deserialize(playlistSearchJson, YandexMusicJson.TypeInfo<ApiResponse<PlaylistSearchTracks>>())!.Result!;
        Assert.Equal(["1", "2"], playlistSearch.PlaylistTrackIds!);
        Assert.Equal(["3"], playlistSearch.SuggestedTrackIds!);

        const string suggestionsJson =
            """
            { "result": { "suggestionsRequestId": "s1", "items": [ { "query": "rock" } ] } }
            """;
        var suggestions = JsonSerializer.Deserialize(suggestionsJson, YandexMusicJson.TypeInfo<ApiResponse<Q2vSuggestions>>())!.Result!;
        Assert.Equal("rock", suggestions.Items![0].Query);
    }
}
