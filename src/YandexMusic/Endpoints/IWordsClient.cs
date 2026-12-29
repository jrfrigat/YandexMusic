using YandexMusic.Models.Words;

namespace YandexMusic.Endpoints;

/// <summary>Endpoints for the words cards (track facts) shown in the player.</summary>
public interface IWordsClient
{
    /// <summary>Gets the words cards for the given tracks.</summary>
    /// <param name="trackIds">The track identifiers.</param>
    /// <param name="viewedCards">The identifiers of the cards already shown, when any.</param>
    /// <param name="viewedBigCards">The cards whose big cards were already shown, when any.</param>
    /// <param name="actionProvider">The action provider the cards are requested for, when specified.</param>
    /// <param name="seeds">The wave seeds the cards are requested in the context of, when any.</param>
    /// <param name="locations">The location or location list the cards are requested for, when restricted.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The words cards grouped by track, or an empty list when none are returned.</returns>
    Task<IReadOnlyList<TrackWordsCards>> GetCardsAsync(
        IReadOnlyList<string> trackIds,
        IReadOnlyList<string>? viewedCards = null,
        IReadOnlyList<WordsViewedBigCard>? viewedBigCards = null,
        string? actionProvider = null,
        IReadOnlyList<string>? seeds = null,
        string? locations = null,
        CancellationToken cancellationToken = default);

    /// <summary>Sends the user's feedback on words cards.</summary>
    /// <param name="feedback">The feedback entries to send.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns><see langword="true"/> when the feedback was accepted.</returns>
    Task<bool> SendCardFeedbackAsync(IReadOnlyList<WordsCardFeedback> feedback, CancellationToken cancellationToken = default);

    /// <summary>Gets the big words cards by their identifiers.</summary>
    /// <param name="bigCardIds">The big card identifiers.</param>
    /// <param name="bigCardContexts">The contexts the big cards are requested in, when any.</param>
    /// <param name="actionProvider">The action provider the cards are requested for, when specified.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The big cards, or an empty list when none are returned.</returns>
    Task<IReadOnlyList<WordsBigCard>> GetBigCardsAsync(
        IReadOnlyList<string> bigCardIds,
        IReadOnlyList<WordsBigCardContext>? bigCardContexts = null,
        string? actionProvider = null,
        CancellationToken cancellationToken = default);
}
