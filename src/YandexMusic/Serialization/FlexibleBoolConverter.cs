using System.Text.Json;
using System.Text.Json.Serialization;

namespace YandexMusic.Serialization;

/// <summary>
/// Reads a nullable JSON value that the API may send as a boolean, a number or a string into a
/// <see cref="bool"/>. Zero, <c>false</c>, <c>"0"</c> and <c>"false"</c> read as false; one and
/// other non-empty values read as true. Writes the value back as a JSON boolean or null.
/// </summary>
internal sealed class FlexibleBoolConverter : JsonConverter<bool?>
{
    /// <inheritdoc />
    public override bool? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.Null:
                return null;
            case JsonTokenType.True:
                return true;
            case JsonTokenType.False:
                return false;
            case JsonTokenType.Number:
                return reader.TryGetInt64(out var number) ? number != 0 : reader.GetDouble() != 0;
            case JsonTokenType.String:
                var text = reader.GetString();
                if (string.IsNullOrEmpty(text))
                {
                    return false;
                }

                if (bool.TryParse(text, out var parsed))
                {
                    return parsed;
                }

                return text != "0";
            default:
                throw new JsonException($"Cannot convert a JSON {reader.TokenType} token to a boolean.");
        }
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, bool? value, JsonSerializerOptions options)
    {
        if (value is { } flag)
        {
            writer.WriteBooleanValue(flag);
        }
        else
        {
            writer.WriteNullValue();
        }
    }
}
