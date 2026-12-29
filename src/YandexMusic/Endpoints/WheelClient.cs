using System.Text.Json;
using YandexMusic.Http;
using YandexMusic.Models.Wheel;

namespace YandexMusic.Endpoints;

/// <summary>The default <see cref="IWheelClient"/> implementation.</summary>
internal sealed class WheelClient : IWheelClient
{
    private readonly IYandexMusicConnection _connection;

    /// <summary>Initializes a new wheel endpoint over the shared connection.</summary>
    /// <param name="connection">The request engine.</param>
    public WheelClient(IYandexMusicConnection connection)
    {
        _connection = connection;
    }

    /// <inheritdoc />
    public async Task<Wheel?> GetAsync(
        WheelContext? context = null,
        IReadOnlyList<WheelFeedback>? feedbacks = null,
        CancellationToken cancellationToken = default)
    {
        var effectiveContext = context ?? new WheelContext { Type = "EMPTY" };
        ValidateFeedbacks(feedbacks);

        using var content = JsonBody.FromObject(writer =>
        {
            writer.WriteStartObject("context");
            if (effectiveContext.Type is not null)
            {
                writer.WriteString("type", effectiveContext.Type);
            }

            if (effectiveContext.Data is { } data)
            {
                writer.WriteStartObject("data");
                if (data.Id is not null)
                {
                    writer.WriteString("id", data.Id);
                }

                if (data.PlaylistUuid is not null)
                {
                    writer.WriteString("playlistUuid", data.PlaylistUuid);
                }

                if (data.Seeds is not null)
                {
                    writer.WriteStartArray("seeds");
                    foreach (var seed in data.Seeds)
                    {
                        writer.WriteStringValue(seed);
                    }

                    writer.WriteEndArray();
                }

                writer.WriteEndObject();
            }

            writer.WriteEndObject();

            writer.WriteStartArray("feedbacks");
            if (feedbacks is not null)
            {
                foreach (var feedback in feedbacks)
                {
                    WriteFeedback(writer, feedback);
                }
            }

            writer.WriteEndArray();
        });

        return await _connection
            .PostAsync<Wheel>("/wheel/new", content, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<bool> SendFeedbacksAsync(IReadOnlyList<WheelFeedback> feedbacks, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(feedbacks);
        ValidateFeedbacks(feedbacks);

        using var content = JsonBody.FromObject(writer =>
        {
            writer.WriteStartArray("feedbacks");
            foreach (var feedback in feedbacks)
            {
                WriteFeedback(writer, feedback);
            }

            writer.WriteEndArray();
        });

        _ = await _connection
            .PostAsync<JsonElement>("/wheel/feedbacks", content, cancellationToken)
            .ConfigureAwait(false);

        return true;
    }

    private static void ValidateFeedbacks(IReadOnlyList<WheelFeedback>? feedbacks)
    {
        if (feedbacks is null)
        {
            return;
        }

        foreach (var feedback in feedbacks)
        {
            if (feedback is null)
            {
                throw new ArgumentException("Feedback entries must not be null.", nameof(feedbacks));
            }
        }
    }

    private static void WriteFeedback(Utf8JsonWriter writer, WheelFeedback feedback)
    {
        writer.WriteStartObject();
        if (feedback.WheelId is not null)
        {
            writer.WriteString("wheelId", feedback.WheelId);
        }

        if (feedback.Timestamp is { } timestamp)
        {
            writer.WriteNumber("timestamp", timestamp);
        }

        if (feedback.EventType is not null)
        {
            writer.WriteString("eventType", feedback.EventType);
        }

        if (feedback.Item is { } item)
        {
            writer.WriteStartObject("item");
            if (item.Type is not null)
            {
                writer.WriteString("type", item.Type);
            }

            if (item.Id is not null)
            {
                writer.WriteString("id", item.Id);
            }

            writer.WriteEndObject();
        }

        if (feedback.Position is { } position)
        {
            writer.WriteNumber("position", position);
        }

        writer.WriteEndObject();
    }
}
