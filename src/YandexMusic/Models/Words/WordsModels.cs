namespace YandexMusic.Models.Words;

/// <summary>The payload of an action triggered from a words card source.</summary>
public sealed class WordsActionPayloadData
{
    /// <summary>The replica text of the voice or chat action.</summary>
    public string? ReplicaText { get; init; }
}

/// <summary>An action payload attached to a words card source: its kind and data.</summary>
public sealed class WordsActionPayload
{
    /// <summary>The action kind.</summary>
    public string? Type { get; init; }

    /// <summary>The action data, when present.</summary>
    public WordsActionPayloadData? Data { get; init; }
}

/// <summary>Analytics metadata attached to a words card.</summary>
public sealed class WordsAnalyticPayload
{
    /// <summary>The analytics object kind.</summary>
    public string? ObjectType { get; init; }

    /// <summary>The identifier of the analytics object.</summary>
    public string? ObjectId { get; init; }
}

/// <summary>The primary action of a words card.</summary>
public sealed class WordsCardAction
{
    /// <summary>The button label.</summary>
    public string? Title { get; init; }

    /// <summary>The link the action opens.</summary>
    public string? Link { get; init; }

    /// <summary>The web link of the action, when present.</summary>
    public string? Weblink { get; init; }

    /// <summary>The mobile app deep link of the action, when present.</summary>
    public string? Deeplink { get; init; }

    /// <summary>Whether the link is opened in the browser.</summary>
    public bool? ViewBrowser { get; init; }
}

/// <summary>An external source or action link attached to a words card.</summary>
public sealed class WordsCardSource
{
    /// <summary>The source title.</summary>
    public string? Title { get; init; }

    /// <summary>The source URL.</summary>
    public string? Url { get; init; }

    /// <summary>The favicon URL of the source.</summary>
    public string? FaviconUrl { get; init; }

    /// <summary>Whether the link is opened in the browser.</summary>
    public bool? ViewBrowser { get; init; }

    /// <summary>The additional action triggered by the source, when present.</summary>
    public WordsActionPayload? Payload { get; init; }
}

/// <summary>A words card: the text shown next to a track, its action, sources and big cards.</summary>
public sealed class WordsCard
{
    /// <summary>The card identifier.</summary>
    public string? Id { get; init; }

    /// <summary>The card text.</summary>
    public string? Text { get; init; }

    /// <summary>The card tags.</summary>
    public IReadOnlyList<string>? Tags { get; init; }

    /// <summary>The primary card action, when present.</summary>
    public WordsCardAction? Action { get; init; }

    /// <summary>The action links attached to the card.</summary>
    public IReadOnlyList<WordsCardSource>? Actions { get; init; }

    /// <summary>The sources of the card.</summary>
    public IReadOnlyList<WordsCardSource>? Sources { get; init; }

    /// <summary>The identifiers of the big cards related to the card.</summary>
    public IReadOnlyList<string>? BigCardIds { get; init; }

    /// <summary>The analytics payload of the card, when present.</summary>
    public WordsAnalyticPayload? AnalyticPayload { get; init; }
}

/// <summary>A words card together with the user's feedback state for it.</summary>
public sealed class WordsCardEntry
{
    /// <summary>The card itself, when present.</summary>
    public WordsCard? Card { get; init; }

    /// <summary>The user's feedback state for the card.</summary>
    public string? FeedbackState { get; init; }
}

/// <summary>One track and the words cards shown for it.</summary>
public sealed class TrackWordsCards
{
    /// <summary>The track identifier.</summary>
    public string? Id { get; init; }

    /// <summary>The content kind.</summary>
    public string? Type { get; init; }

    /// <summary>The cards for the track.</summary>
    public IReadOnlyList<WordsCardEntry>? Cards { get; init; }
}

/// <summary>The context a big words card is requested in: its card, track and parent card.</summary>
public sealed class WordsBigCardContext
{
    /// <summary>The big card identifier.</summary>
    public string? BigCardId { get; init; }

    /// <summary>The track identifier.</summary>
    public string? TrackId { get; init; }

    /// <summary>The parent card identifier.</summary>
    public string? CardId { get; init; }
}

/// <summary>The user's feedback on a words card or a big card.</summary>
public sealed class WordsCardFeedback
{
    /// <summary>The card identifier.</summary>
    public string? Id { get; init; }

    /// <summary>The big card identifier, when the feedback is about a big card.</summary>
    public string? BigCardId { get; init; }

    /// <summary>The feedback state.</summary>
    public string? FeedbackState { get; init; }
}

/// <summary>A big words card: its text and the action links attached to it.</summary>
public sealed class WordsBigCard
{
    /// <summary>The big card identifier.</summary>
    public string? Id { get; init; }

    /// <summary>The big card text.</summary>
    public string? Text { get; init; }

    /// <summary>The links or actions of the big card.</summary>
    public IReadOnlyList<WordsCardSource>? Actions { get; init; }
}

/// <summary>A card and its big cards that the client has already shown.</summary>
public sealed class WordsViewedBigCard
{
    /// <summary>The card identifier.</summary>
    public string? CardId { get; init; }

    /// <summary>The identifiers of the big cards shown for the card.</summary>
    public IReadOnlyList<string>? BigCardIds { get; init; }
}
