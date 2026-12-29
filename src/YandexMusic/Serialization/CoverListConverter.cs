using System.Text.Json;
using System.Text.Json.Serialization;
using YandexMusic.Models;

namespace YandexMusic.Serialization;

/// <summary>
/// Reads a list of covers that some landing responses send either as full cover objects or as bare
/// URI strings. A string element becomes a <see cref="Cover"/> with only its <see cref="Cover.Uri"/>
/// set.
/// </summary>
internal sealed class CoverListConverter : JsonConverter<IReadOnlyList<Cover>>
{
    /// <inheritdoc />
    public override IReadOnlyList<Cover>? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
        {
            return null;
        }

        if (reader.TokenType != JsonTokenType.StartArray)
        {
            throw new JsonException($"Expected an array of covers but found {reader.TokenType}.");
        }

        var covers = new List<Cover>();
        var coverInfo = YandexMusicJson.TypeInfo<Cover>();

        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
            switch (reader.TokenType)
            {
                case JsonTokenType.String:
                    covers.Add(new Cover { Uri = reader.GetString() });
                    break;
                case JsonTokenType.StartObject:
                    var cover = JsonSerializer.Deserialize(ref reader, coverInfo);
                    if (cover is not null)
                    {
                        covers.Add(cover);
                    }

                    break;
                default:
                    throw new JsonException($"Cannot convert a JSON {reader.TokenType} token to a cover.");
            }
        }

        return covers;
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, IReadOnlyList<Cover> value, JsonSerializerOptions options)
    {
        writer.WriteStartArray();
        var coverInfo = YandexMusicJson.TypeInfo<Cover>();
        foreach (var cover in value)
        {
            JsonSerializer.Serialize(writer, cover, coverInfo);
        }

        writer.WriteEndArray();
    }
}
