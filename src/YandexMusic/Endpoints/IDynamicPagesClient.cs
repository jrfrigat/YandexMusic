using YandexMusic.Models.DynamicPages;

namespace YandexMusic.Endpoints;

/// <summary>
/// Endpoints for dynamic pages: the main page communication, the splash screen, DivKit screens
/// and the polling and feedback flow of dynamic page triggers.
/// </summary>
public interface IDynamicPagesClient
{
    /// <summary>Gets the communication shown on the main page.</summary>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The main page communication, or <see langword="null"/> when there is none.</returns>
    Task<MainPageCommunication?> GetMainPageCommunicationAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets the application splash screen.</summary>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The splash screen, or <see langword="null"/> when there is none.</returns>
    Task<SplashScreen?> GetSplashAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets a dynamic page screen by its identifier.</summary>
    /// <param name="screenId">The unique screen identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The dynamic page screen, or <see langword="null"/> when it does not exist.</returns>
    Task<DynamicPageScreen?> GetScreenAsync(string screenId, CancellationToken cancellationToken = default);

    /// <summary>Gets the triggers of one anchor.</summary>
    /// <param name="anchorId">The unique anchor identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The triggers of the anchor, or <see langword="null"/> when there are none.</returns>
    Task<DynamicPageTriggers?> GetTriggerAsync(string anchorId, CancellationToken cancellationToken = default);

    /// <summary>Polls the triggers of several anchors.</summary>
    /// <param name="anchorIds">The unique anchor identifiers.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The triggers of the anchors, or <see langword="null"/> when the server returns none.</returns>
    Task<DynamicPageTriggers?> GetTriggersAsync(IReadOnlyList<string> anchorIds, CancellationToken cancellationToken = default);

    /// <summary>Polls the triggers of several anchors using the second API version.</summary>
    /// <param name="anchorIds">The unique anchor identifiers.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The triggers of the anchors, or <see langword="null"/> when the server returns none.</returns>
    Task<DynamicPageTriggers?> GetTriggersV2Async(IReadOnlyList<string> anchorIds, CancellationToken cancellationToken = default);

    /// <summary>Polls the triggers of several anchors using the third API version.</summary>
    /// <param name="anchorIds">The unique anchor identifiers.</param>
    /// <param name="targetDomain">The domains the triggers are requested for, when restricted.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The triggers of the anchors, or <see langword="null"/> when the server returns none.</returns>
    Task<DynamicPageTriggers?> GetTriggersV3Async(
        IReadOnlyList<string> anchorIds,
        IReadOnlyDictionary<string, IReadOnlyList<string>>? targetDomain = null,
        CancellationToken cancellationToken = default);

    /// <summary>Reports that a trigger was shown for the given anchors and screen.</summary>
    /// <param name="anchorIds">The unique anchor identifiers of the shown trigger.</param>
    /// <param name="screenId">The screen identifier taken from the trigger.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns><see langword="true"/> when the report was sent.</returns>
    Task<bool> SendTriggerShownAsync(IReadOnlyList<string> anchorIds, string screenId, CancellationToken cancellationToken = default);

    /// <summary>Reports that a trigger was shown using the second API version and returns the next triggers.</summary>
    /// <param name="anchorIds">The unique anchor identifiers of the shown trigger.</param>
    /// <param name="feedbackToken">The feedback token taken from the trigger.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The next triggers, or <see langword="null"/> when the server returns none.</returns>
    Task<DynamicPageTriggers?> SendTriggerShownV2Async(IReadOnlyList<string> anchorIds, string feedbackToken, CancellationToken cancellationToken = default);

    /// <summary>Reports that a trigger was shown using the third API version.</summary>
    /// <param name="feedbackToken">The feedback token taken from the trigger.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns><see langword="true"/> when the report was sent.</returns>
    Task<bool> SendTriggerShownV3Async(string feedbackToken, CancellationToken cancellationToken = default);

    /// <summary>Reports that an action was performed on a trigger, for the given anchors and screen.</summary>
    /// <param name="anchorIds">The unique anchor identifiers of the trigger.</param>
    /// <param name="screenId">The screen identifier taken from the trigger.</param>
    /// <param name="actionId">The identifier of the performed action.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns><see langword="true"/> when the report was sent.</returns>
    Task<bool> SendTriggerActionAsync(
        IReadOnlyList<string> anchorIds,
        string screenId,
        string actionId,
        CancellationToken cancellationToken = default);

    /// <summary>Reports a trigger action using the second API version and returns the next triggers.</summary>
    /// <param name="anchorIds">The unique anchor identifiers of the trigger.</param>
    /// <param name="actionId">The identifier of the performed action.</param>
    /// <param name="feedbackToken">The feedback token taken from the trigger.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The next triggers, or <see langword="null"/> when the server returns none.</returns>
    Task<DynamicPageTriggers?> SendTriggerActionV2Async(
        IReadOnlyList<string> anchorIds,
        string actionId,
        string feedbackToken,
        CancellationToken cancellationToken = default);

    /// <summary>Reports a trigger action using the third API version.</summary>
    /// <param name="actionId">The identifier of the performed action.</param>
    /// <param name="feedbackToken">The feedback token taken from the trigger.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns><see langword="true"/> when the report was sent.</returns>
    Task<bool> SendTriggerActionV3Async(string actionId, string feedbackToken, CancellationToken cancellationToken = default);

    /// <summary>Gets the status of a promotional code offered on a dynamic page.</summary>
    /// <param name="variantTag">The variant tag of the promotion.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The activation state, or <see langword="null"/> when it is unavailable.</returns>
    Task<PromoCodeActivation?> GetPromoCodeStatusAsync(string variantTag, CancellationToken cancellationToken = default);

    /// <summary>Consumes a promotional code session offered on a dynamic page.</summary>
    /// <param name="sessionId">The promotion session identifier.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The activation state, or <see langword="null"/> when it is unavailable.</returns>
    Task<PromoCodeActivation?> ConsumePromoCodeAsync(string sessionId, CancellationToken cancellationToken = default);
}
