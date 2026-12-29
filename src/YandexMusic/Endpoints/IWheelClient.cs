using YandexMusic.Models.Wheel;

namespace YandexMusic.Endpoints;

/// <summary>Endpoints for the wheel of personalized recommendations and its feedback.</summary>
public interface IWheelClient
{
    /// <summary>Gets a new wheel for the given context.</summary>
    /// <param name="context">The context to build the wheel for; an empty context is used when omitted.</param>
    /// <param name="feedbacks">Feedback events to attach to the request, when any.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The wheel, or <see langword="null"/> when unavailable.</returns>
    Task<Wheel?> GetAsync(
        WheelContext? context = null,
        IReadOnlyList<WheelFeedback>? feedbacks = null,
        CancellationToken cancellationToken = default);

    /// <summary>Sends wheel feedback events.</summary>
    /// <param name="feedbacks">The feedback events to send.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns><see langword="true"/> when the events were accepted.</returns>
    Task<bool> SendFeedbacksAsync(IReadOnlyList<WheelFeedback> feedbacks, CancellationToken cancellationToken = default);
}
