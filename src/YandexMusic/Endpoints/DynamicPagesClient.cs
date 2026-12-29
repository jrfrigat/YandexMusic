using System.Text.Json;
using YandexMusic.Http;
using YandexMusic.Models.DynamicPages;

namespace YandexMusic.Endpoints;

/// <summary>The default <see cref="IDynamicPagesClient"/> implementation.</summary>
internal sealed class DynamicPagesClient : IDynamicPagesClient
{
    private readonly IYandexMusicConnection _connection;

    /// <summary>Initializes a new dynamic pages endpoint over the shared connection.</summary>
    /// <param name="connection">The request engine.</param>
    public DynamicPagesClient(IYandexMusicConnection connection)
    {
        _connection = connection;
    }

    /// <inheritdoc />
    public Task<MainPageCommunication?> GetMainPageCommunicationAsync(CancellationToken cancellationToken = default)
        => _connection.GetAsync<MainPageCommunication>("/dynamic-pages/main-page-communication", cancellationToken);

    /// <inheritdoc />
    public Task<SplashScreen?> GetSplashAsync(CancellationToken cancellationToken = default)
        => _connection.GetAsync<SplashScreen>("/dynamic-pages/splash", cancellationToken);

    /// <inheritdoc />
    public Task<DynamicPageScreen?> GetScreenAsync(string screenId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(screenId);
        return _connection.GetAsync<DynamicPageScreen>(
            $"/dynamic-pages/div-screens/{Uri.EscapeDataString(screenId)}",
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<DynamicPageTriggers?> GetTriggerAsync(string anchorId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(anchorId);
        return _connection.GetAsync<DynamicPageTriggers>(
            $"/dynamic-pages/trigger/polling/{Uri.EscapeDataString(anchorId)}",
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<DynamicPageTriggers?> GetTriggersAsync(IReadOnlyList<string> anchorIds, CancellationToken cancellationToken = default)
        => PostTriggersAsync("/dynamic-pages/trigger/polling", anchorIds, targetDomain: null, cancellationToken);

    /// <inheritdoc />
    public Task<DynamicPageTriggers?> GetTriggersV2Async(IReadOnlyList<string> anchorIds, CancellationToken cancellationToken = default)
        => PostTriggersAsync("/dynamic-pages/v2/trigger/polling", anchorIds, targetDomain: null, cancellationToken);

    /// <inheritdoc />
    public Task<DynamicPageTriggers?> GetTriggersV3Async(
        IReadOnlyList<string> anchorIds,
        IReadOnlyDictionary<string, IReadOnlyList<string>>? targetDomain = null,
        CancellationToken cancellationToken = default)
        => PostTriggersAsync("/dynamic-pages/v3/trigger/polling", anchorIds, targetDomain, cancellationToken);

    /// <inheritdoc />
    public async Task<bool> SendTriggerShownAsync(IReadOnlyList<string> anchorIds, string screenId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(anchorIds);
        ArgumentException.ThrowIfNullOrWhiteSpace(screenId);

        using var content = JsonBody.FromObject(writer =>
        {
            WriteStringArray(writer, "anchorIds", anchorIds);
            writer.WriteString("screenId", screenId);
        });

        _ = await _connection
            .PostAsync<JsonElement>("/dynamic-pages/trigger/shown", content, cancellationToken)
            .ConfigureAwait(false);

        return true;
    }

    /// <inheritdoc />
    public async Task<DynamicPageTriggers?> SendTriggerShownV2Async(IReadOnlyList<string> anchorIds, string feedbackToken, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(anchorIds);
        ArgumentException.ThrowIfNullOrWhiteSpace(feedbackToken);

        using var content = JsonBody.FromObject(writer =>
        {
            WriteStringArray(writer, "anchorIds", anchorIds);
            writer.WriteString("feedbackToken", feedbackToken);
        });

        return await _connection
            .PostAsync<DynamicPageTriggers>("/dynamic-pages/v2/trigger/shown", content, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<bool> SendTriggerShownV3Async(string feedbackToken, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(feedbackToken);

        using var content = JsonBody.FromObject(writer => writer.WriteString("feedbackToken", feedbackToken));
        _ = await _connection
            .PostAsync<JsonElement>("/dynamic-pages/v3/trigger/shown", content, cancellationToken)
            .ConfigureAwait(false);

        return true;
    }

    /// <inheritdoc />
    public async Task<bool> SendTriggerActionAsync(
        IReadOnlyList<string> anchorIds,
        string screenId,
        string actionId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(anchorIds);
        ArgumentException.ThrowIfNullOrWhiteSpace(screenId);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionId);

        using var content = JsonBody.FromObject(writer =>
        {
            WriteStringArray(writer, "anchorIds", anchorIds);
            writer.WriteString("screenId", screenId);
            writer.WriteString("actionId", actionId);
        });

        _ = await _connection
            .PostAsync<JsonElement>("/dynamic-pages/trigger/action", content, cancellationToken)
            .ConfigureAwait(false);

        return true;
    }

    /// <inheritdoc />
    public async Task<DynamicPageTriggers?> SendTriggerActionV2Async(
        IReadOnlyList<string> anchorIds,
        string actionId,
        string feedbackToken,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(anchorIds);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(feedbackToken);

        using var content = JsonBody.FromObject(writer =>
        {
            WriteStringArray(writer, "anchorIds", anchorIds);
            writer.WriteString("actionId", actionId);
            writer.WriteString("feedbackToken", feedbackToken);
        });

        return await _connection
            .PostAsync<DynamicPageTriggers>("/dynamic-pages/v2/trigger/action", content, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<bool> SendTriggerActionV3Async(string actionId, string feedbackToken, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(feedbackToken);

        using var content = JsonBody.FromObject(writer =>
        {
            writer.WriteString("actionId", actionId);
            writer.WriteString("feedbackToken", feedbackToken);
        });

        _ = await _connection
            .PostAsync<JsonElement>("/dynamic-pages/v3/trigger/action", content, cancellationToken)
            .ConfigureAwait(false);

        return true;
    }

    /// <inheritdoc />
    public async Task<PromoCodeActivation?> GetPromoCodeStatusAsync(string variantTag, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(variantTag);

        using var content = JsonBody.FromObject(writer => writer.WriteString("variantTag", variantTag));
        return await _connection
            .PostAsync<PromoCodeActivation>("/dynamic-pages/promocodes/status", content, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<PromoCodeActivation?> ConsumePromoCodeAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);

        using var content = JsonBody.FromObject(writer => writer.WriteString("sessionId", sessionId));
        return await _connection
            .PostAsync<PromoCodeActivation>("/dynamic-pages/promocodes/consume", content, cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task<DynamicPageTriggers?> PostTriggersAsync(
        string url,
        IReadOnlyList<string> anchorIds,
        IReadOnlyDictionary<string, IReadOnlyList<string>>? targetDomain,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(anchorIds);

        using var content = JsonBody.FromObject(writer =>
        {
            WriteStringArray(writer, "anchorIds", anchorIds);
            if (targetDomain is null)
            {
                return;
            }

            writer.WriteStartObject("targetDomain");
            foreach (var (domain, values) in targetDomain)
            {
                WriteStringArray(writer, domain, values);
            }

            writer.WriteEndObject();
        });

        return await _connection
            .PostAsync<DynamicPageTriggers>(url, content, cancellationToken)
            .ConfigureAwait(false);
    }

    private static void WriteStringArray(Utf8JsonWriter writer, string name, IReadOnlyList<string> values)
    {
        writer.WriteStartArray(name);
        foreach (var value in values)
        {
            writer.WriteStringValue(value);
        }

        writer.WriteEndArray();
    }
}
