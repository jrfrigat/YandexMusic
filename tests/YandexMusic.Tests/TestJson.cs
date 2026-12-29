using System.Text.Json;

namespace YandexMusic.Tests;

/// <summary>Independent JSON element parsing for request assertions.</summary>
internal static class TestJson
{
    /// <summary>Parses JSON into a detached element that outlives the temporary document.</summary>
    /// <param name="json">The JSON text.</param>
    /// <returns>The parsed element.</returns>
    public static JsonElement Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}
