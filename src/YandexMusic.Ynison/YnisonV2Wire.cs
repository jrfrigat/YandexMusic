using System.Buffers;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace YandexMusic.Ynison;

/// <summary>The server asked a v2 client to continue on protocol v1.</summary>
internal sealed record V2FallbackInfo(string Message, string Rid);

/// <summary>
/// Serialization entry points and error classification for protocol v2 frames. Incoming frames
/// accept both snake_case and camelCase keys; outgoing frames use snake_case.
/// </summary>
internal static class YnisonV2Wire
{
    private const string ProtocolUnsupportedCode = "400090005";
    private const string FallbackRequiredCode = "400090004";
    private const string FallbackContract = "CONTRACT_V1_FALLBACK_REQUIRED";
    private const string FallbackReason = "ACTIVE_DEVICE_USES_V1";

    /// <summary>Serializes a v2 request to snake_case JSON.</summary>
    /// <param name="request">The request to serialize.</param>
    /// <returns>The JSON text.</returns>
    public static string Serialize(V2PutYnisonStateRequest request)
        => JsonSerializer.Serialize(request, YnisonJson.TypeInfo<V2PutYnisonStateRequest>());

    /// <summary>Deserializes a v2 response, normalizing camelCase keys to snake_case first.</summary>
    /// <param name="frame">The raw frame text.</param>
    /// <returns>The response, or <see langword="null"/> when the frame is JSON null.</returns>
    public static V2PutYnisonStateResponse? DeserializeResponse(string frame)
    {
        using var document = JsonDocument.Parse(frame);
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            WriteNormalized(document.RootElement, writer);
        }

        return JsonSerializer.Deserialize(
            buffer.WrittenSpan,
            YnisonJson.TypeInfo<V2PutYnisonStateResponse>());
    }

    /// <summary>Checks whether an error frame asks a v2 client to switch to v1.</summary>
    /// <param name="frame">The raw error frame text.</param>
    /// <param name="fallback">The parsed fallback request, when the frame is one.</param>
    /// <returns><see langword="true"/> when the frame is a fallback request.</returns>
    public static bool TryParseFallback(string frame, out V2FallbackInfo? fallback)
    {
        fallback = null;
        if (!frame.Contains("\"error\"", StringComparison.Ordinal))
        {
            return false;
        }

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(frame);
        }
        catch (JsonException)
        {
            return false;
        }

        using (document)
        {
            if (document.RootElement.ValueKind != JsonValueKind.Object
                || !document.RootElement.TryGetProperty("error", out var payload)
                || payload.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            if (ReadText(payload, "grpc_code") != "9")
            {
                return false;
            }

            var details = ReadDetails(payload, "extra_headers");
            foreach (var pair in ReadDetails(payload, "details"))
            {
                details[pair.Key] = pair.Value;
            }

            var errorCode = details.TryGetValue("ynison-error-code", out var code) ? code : string.Empty;
            var message = $"The server does not support Ynison v2: {ReadText(payload, "message")} ({errorCode})";
            if (string.Equals(errorCode, ProtocolUnsupportedCode, StringComparison.Ordinal))
            {
                fallback = new V2FallbackInfo(message, string.Empty);
                return true;
            }

            var rid = details.TryGetValue("rid", out var ridValue) ? ridValue : string.Empty;
            if (!string.Equals(errorCode, FallbackRequiredCode, StringComparison.Ordinal) || rid.Length == 0)
            {
                return false;
            }

            if (!Matches(details, "contract_code", FallbackContract)
                || !Matches(details, "reason", FallbackReason)
                || !Matches(details, "command_applied", "false"))
            {
                return false;
            }

            fallback = new V2FallbackInfo(message, rid);
            return true;
        }
    }

    private static bool Matches(Dictionary<string, string> details, string key, string expected)
        => details.TryGetValue(key, out var value) && string.Equals(value, expected, StringComparison.OrdinalIgnoreCase);

    private static Dictionary<string, string> ReadDetails(JsonElement payload, string name)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        if (!payload.TryGetProperty(name, out var details) || details.ValueKind != JsonValueKind.Object)
        {
            return result;
        }

        foreach (var property in details.EnumerateObject())
        {
            if (property.Value.ValueKind == JsonValueKind.String)
            {
                result[property.Name.ToLowerInvariant()] = property.Value.GetString() ?? string.Empty;
            }
            else if (property.Value.ValueKind == JsonValueKind.Number)
            {
                result[property.Name.ToLowerInvariant()] = property.Value.GetRawText();
            }
        }

        return result;
    }

    private static string ReadText(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value))
        {
            return string.Empty;
        }

        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString() ?? string.Empty,
            JsonValueKind.Number => value.GetRawText(),
            _ => string.Empty,
        };
    }

    private static void WriteNormalized(JsonElement element, Utf8JsonWriter writer)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                writer.WriteStartObject();
                foreach (var property in element.EnumerateObject())
                {
                    writer.WritePropertyName(NormalizeKey(property.Name));
                    WriteNormalized(property.Value, writer);
                }

                writer.WriteEndObject();
                break;
            case JsonValueKind.Array:
                writer.WriteStartArray();
                foreach (var item in element.EnumerateArray())
                {
                    WriteNormalized(item, writer);
                }

                writer.WriteEndArray();
                break;
            case JsonValueKind.String:
                writer.WriteStringValue(element.GetString());
                break;
            case JsonValueKind.Number:
                writer.WriteRawValue(element.GetRawText(), skipInputValidation: true);
                break;
            case JsonValueKind.True:
                writer.WriteBooleanValue(true);
                break;
            case JsonValueKind.False:
                writer.WriteBooleanValue(false);
                break;
            default:
                writer.WriteNullValue();
                break;
        }
    }

    private static string NormalizeKey(string key)
    {
        var hasUpper = false;
        foreach (var symbol in key)
        {
            if (char.IsUpper(symbol))
            {
                hasUpper = true;
                break;
            }
        }

        if (!hasUpper)
        {
            return key;
        }

        var builder = new StringBuilder(key.Length + 4);
        foreach (var symbol in key)
        {
            if (char.IsUpper(symbol) && builder.Length > 0 && builder[^1] != '_')
            {
                builder.Append('_');
            }

            builder.Append(char.ToLowerInvariant(symbol));
        }

        return builder.ToString();
    }

    /// <summary>Parses a numeric enum token when the server sent a number instead of a name.</summary>
    /// <param name="value">The raw enum text.</param>
    /// <param name="number">The parsed value.</param>
    /// <returns><see langword="true"/> when the text is a number.</returns>
    internal static bool TryEnumNumber(string? value, out int number)
    {
        number = 0;
        return !string.IsNullOrEmpty(value)
            && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out number);
    }
}
