using System.Text.Json;
using YandexMusic.Http;
using YandexMusic.Models.Words;

namespace YandexMusic.Endpoints;

/// <summary>The default <see cref="IWordsClient"/> implementation.</summary>
internal sealed class WordsClient : IWordsClient
{
    private readonly IYandexMusicConnection _connection;

    /// <summary>Initializes a new words endpoint over the shared connection.</summary>
    /// <param name="connection">The request engine.</param>
    public WordsClient(IYandexMusicConnection connection)
    {
        _connection = connection;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<TrackWordsCards>> GetCardsAsync(
        IReadOnlyList<string> trackIds,
        IReadOnlyList<string>? viewedCards = null,
        IReadOnlyList<WordsViewedBigCard>? viewedBigCards = null,
        string? actionProvider = null,
        IReadOnlyList<string>? seeds = null,
        string? locations = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(trackIds);
        ValidateItems(viewedBigCards, nameof(viewedBigCards));

        using var content = JsonBody.FromObject(writer =>
        {
            WriteStringArray(writer, "trackIds", trackIds);
            if (viewedCards is not null)
            {
                WriteStringArray(writer, "viewedCards", viewedCards);
            }

            if (viewedBigCards is not null)
            {
                writer.WriteStartArray("viewedBigCards");
                foreach (var viewed in viewedBigCards)
                {
                    writer.WriteStartObject();
                    if (viewed.CardId is not null)
                    {
                        writer.WriteString("cardId", viewed.CardId);
                    }

                    if (viewed.BigCardIds is not null)
                    {
                        WriteStringArray(writer, "bigCardIds", viewed.BigCardIds);
                    }

                    writer.WriteEndObject();
                }

                writer.WriteEndArray();
            }

            if (actionProvider is not null)
            {
                writer.WriteString("actionProvider", actionProvider);
            }

            if (seeds is not null)
            {
                writer.WriteStartObject("waveContext");
                WriteStringArray(writer, "seeds", seeds);
                writer.WriteEndObject();
            }
        });

        var url = "/words/cards";
        if (locations is not null)
        {
            url += $"?locations={Uri.EscapeDataString(locations)}";
        }

        var result = await _connection
            .PostAsync<List<TrackWordsCards>>(url, content, cancellationToken)
            .ConfigureAwait(false);

        return result ?? (IReadOnlyList<TrackWordsCards>)[];
    }

    /// <inheritdoc />
    public async Task<bool> SendCardFeedbackAsync(IReadOnlyList<WordsCardFeedback> feedback, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(feedback);
        ValidateItems(feedback, nameof(feedback));

        using var content = JsonBody.FromObject(writer =>
        {
            writer.WriteStartArray("feedback");
            foreach (var entry in feedback)
            {
                writer.WriteStartObject();
                if (entry.Id is not null)
                {
                    writer.WriteString("id", entry.Id);
                }

                if (entry.BigCardId is not null)
                {
                    writer.WriteString("bigCardId", entry.BigCardId);
                }

                if (entry.FeedbackState is not null)
                {
                    writer.WriteString("feedbackState", entry.FeedbackState);
                }

                writer.WriteEndObject();
            }

            writer.WriteEndArray();
        });

        _ = await _connection
            .PutAsync<JsonElement>("/words/cards/feedback", content, cancellationToken)
            .ConfigureAwait(false);

        return true;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<WordsBigCard>> GetBigCardsAsync(
        IReadOnlyList<string> bigCardIds,
        IReadOnlyList<WordsBigCardContext>? bigCardContexts = null,
        string? actionProvider = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(bigCardIds);
        ValidateItems(bigCardContexts, nameof(bigCardContexts));

        using var content = JsonBody.FromObject(writer =>
        {
            WriteStringArray(writer, "bigCardIds", bigCardIds);
            if (bigCardContexts is not null)
            {
                writer.WriteStartArray("bigCardContexts");
                foreach (var context in bigCardContexts)
                {
                    writer.WriteStartObject();
                    if (context.BigCardId is not null)
                    {
                        writer.WriteString("bigCardId", context.BigCardId);
                    }

                    if (context.TrackId is not null)
                    {
                        writer.WriteString("trackId", context.TrackId);
                    }

                    if (context.CardId is not null)
                    {
                        writer.WriteString("cardId", context.CardId);
                    }

                    writer.WriteEndObject();
                }

                writer.WriteEndArray();
            }

            if (actionProvider is not null)
            {
                writer.WriteString("actionProvider", actionProvider);
            }
        });

        var result = await _connection
            .PostAsync<List<WordsBigCard>>("/words/big-cards", content, cancellationToken)
            .ConfigureAwait(false);

        return result ?? (IReadOnlyList<WordsBigCard>)[];
    }

    private static void ValidateItems<T>(IReadOnlyList<T>? items, string parameterName)
        where T : class
    {
        if (items is null)
        {
            return;
        }

        foreach (var item in items)
        {
            if (item is null)
            {
                throw new ArgumentException("Entries must not be null.", parameterName);
            }
        }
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
