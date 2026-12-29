using System.Text;
using System.Text.Json;

namespace YandexMusic.Ynison;

/// <summary>
/// Records the frames exchanged with Ynison into a JSON-lines file for diagnostics and replay tests.
/// String values that identify content or devices are replaced by stable aliases; the token is never
/// recorded because it travels only in the connection headers.
/// </summary>
public class YnisonFrameRecorder : IDisposable
{
    private static readonly HashSet<string> SafeStringKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "type", "playable_type", "entity_type", "repeat_mode", "entity_context",
        "activity_interception_type", "source_type", "connection_type", "shuffle_mode",
        "set_repeat_mode", "set_shuffle_mode", "recommendation_type", "stream_type",
    };

    private static readonly HashSet<string> ClockKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "progress_ms", "duration_ms", "timestamp_ms", "player_action_timestamp_ms",
        "action_timestamp_ms", "initial_position_ms", "position_ms",
    };

    private readonly StreamWriter _writer;
    private readonly object _gate = new();
    private readonly Dictionary<string, string> _aliases = new(StringComparer.Ordinal);
    private int _disposed;

    /// <summary>Creates a recorder that writes to <paramref name="fileName"/>, replacing any existing file.</summary>
    /// <param name="fileName">The output JSON-lines path.</param>
    public YnisonFrameRecorder(string fileName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);

        var directory = Path.GetDirectoryName(Path.GetFullPath(fileName));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        _writer = new StreamWriter(
            new FileStream(fileName, FileMode.Create, FileAccess.Write, FileShare.Read),
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        TryRestrictPermissions(fileName);
    }

    /// <summary>The path of the recording file.</summary>
    public string FileName => ((FileStream)_writer.BaseStream).Name;

    /// <summary>Records one frame, redacting sensitive values first.</summary>
    /// <param name="direction">The frame direction: <c>sent</c> or <c>received</c>.</param>
    /// <param name="frame">The raw frame text.</param>
    internal void Record(string direction, string frame)
    {
        if (Volatile.Read(ref _disposed) == 1)
        {
            return;
        }

        lock (_gate)
        {
            if (Volatile.Read(ref _disposed) == 1)
            {
                return;
            }

            var redacted = Redact(frame);
            using var stream = new MemoryStream();
            using (var writer = new Utf8JsonWriter(stream))
            {
                writer.WriteStartObject();
                writer.WriteString("direction", direction);
                writer.WritePropertyName("frame");
                writer.WriteRawValue(redacted, skipInputValidation: true);
                writer.WriteEndObject();
            }

            _writer.WriteLine(Encoding.UTF8.GetString(stream.ToArray()));
            _writer.Flush();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Releases the output file when the recorder is disposed explicitly.</summary>
    /// <param name="disposing"><see langword="true"/> when called from <see cref="Dispose"/>.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 1)
        {
            return;
        }

        if (disposing)
        {
            lock (_gate)
            {
                _writer.Dispose();
            }
        }
    }

    private string Redact(string frame)
    {
        try
        {
            using var document = JsonDocument.Parse(frame);
            using var stream = new MemoryStream();
            using (var writer = new Utf8JsonWriter(stream))
            {
                WriteRedacted(writer, document.RootElement, parentKey: null);
            }

            return Encoding.UTF8.GetString(stream.ToArray());
        }
        catch (JsonException)
        {
            // Not JSON: record a length marker instead of the raw bytes.
            using var stream = new MemoryStream();
            using (var writer = new Utf8JsonWriter(stream))
            {
                writer.WriteStringValue($"<invalid frame of {frame.Length} chars>");
            }

            return Encoding.UTF8.GetString(stream.ToArray());
        }
    }

    private void WriteRedacted(Utf8JsonWriter writer, JsonElement element, string? parentKey)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                writer.WriteStartObject();
                foreach (var property in element.EnumerateObject())
                {
                    writer.WritePropertyName(property.Name);
                    WriteRedacted(writer, property.Value, property.Name);
                }

                writer.WriteEndObject();
                break;
            case JsonValueKind.Array:
                writer.WriteStartArray();
                foreach (var item in element.EnumerateArray())
                {
                    WriteRedacted(writer, item, parentKey);
                }

                writer.WriteEndArray();
                break;
            case JsonValueKind.String:
                writer.WriteStringValue(RedactString(parentKey, element.GetString() ?? string.Empty));
                break;
            case JsonValueKind.Number:
                if (parentKey is not null && ClockKeys.Contains(parentKey))
                {
                    writer.WriteNumberValue(0);
                }
                else
                {
                    element.WriteTo(writer);
                }

                break;
            default:
                element.WriteTo(writer);
                break;
        }
    }

    private string RedactString(string? key, string value)
    {
        if (key is not null && SafeStringKeys.Contains(key))
        {
            return value;
        }

        if (!_aliases.TryGetValue(value, out var alias))
        {
            alias = $"value-{_aliases.Count + 1}";
            _aliases[value] = alias;
        }

        return alias;
    }

    private static void TryRestrictPermissions(string fileName)
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        try
        {
            File.SetUnixFileMode(fileName, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }
        catch (Exception)
        {
            // Best effort: the recording still stays private enough for diagnostics.
        }
    }
}

/// <summary>Short alias of <see cref="YnisonFrameRecorder"/> matching the reference library naming.</summary>
public sealed class FrameRecorder : YnisonFrameRecorder
{
    /// <summary>Creates a recorder writing to <paramref name="fileName"/>.</summary>
    /// <param name="fileName">The output JSON-lines path.</param>
    public FrameRecorder(string fileName)
        : base(fileName)
    {
    }
}
