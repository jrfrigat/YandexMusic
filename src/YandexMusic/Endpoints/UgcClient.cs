using System.Text.Json;
using YandexMusic.Http;
using YandexMusic.Models.Ugc;
using YandexMusic.Serialization;

namespace YandexMusic.Endpoints;

/// <summary>The default <see cref="IUgcClient"/> implementation.</summary>
internal sealed class UgcClient : IUgcClient
{
    private readonly IYandexMusicConnection _connection;

    /// <summary>Initializes a new UGC endpoint over the shared connection.</summary>
    /// <param name="connection">The request engine.</param>
    public UgcClient(IYandexMusicConnection connection)
    {
        _connection = connection;
    }

    /// <inheritdoc />
    public async Task<UgcUpload?> GetUploadUrlAsync(
        string userId,
        string filename,
        string kind,
        string? visibility = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentException.ThrowIfNullOrWhiteSpace(filename);
        ArgumentException.ThrowIfNullOrWhiteSpace(kind);

        var url =
            $"/loader/upload-url?uid={Uri.EscapeDataString(userId)}" +
            $"&playlist-id={Uri.EscapeDataString($"{userId}:{kind}")}" +
            $"&path={Uri.EscapeDataString(filename)}";
        if (!string.IsNullOrEmpty(visibility))
        {
            url += $"&visibility={Uri.EscapeDataString(visibility)}";
        }

        var result = await _connection
            .PostAsync<JsonElement>(url, null, cancellationToken)
            .ConfigureAwait(false);

        if (result.ValueKind == JsonValueKind.String)
        {
            throw new YandexMusicException(result.GetString() ?? "The upload was refused.");
        }

        if (result.ValueKind is JsonValueKind.Object)
        {
            return result.Deserialize(YandexMusicJson.TypeInfo<UgcUpload>());
        }

        return null;
    }

    /// <inheritdoc />
    public async Task<bool> UploadFileAsync(
        UgcUpload upload,
        Stream file,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(upload);
        ArgumentNullException.ThrowIfNull(file);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        if (string.IsNullOrEmpty(upload.PostTarget))
        {
            throw new ArgumentException("The upload has no post target.", nameof(upload));
        }

        _ = await _connection
            .UploadAsync<JsonElement>(upload.PostTarget, "file", fileName, file, withAuthorization: false, cancellationToken)
            .ConfigureAwait(false);
        return true;
    }

    /// <inheritdoc />
    public async Task<bool> ChangeTrackAsync(
        string trackId,
        string artist,
        string title,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(trackId);
        ArgumentException.ThrowIfNullOrWhiteSpace(artist);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        using var content = JsonBody.FromObject(writer =>
        {
            writer.WriteString("artist", artist);
            writer.WriteString("title", title);
        });

        _ = await _connection
            .PostAsync<JsonElement>($"/ugc/tracks/{Uri.EscapeDataString(trackId)}/change", content, cancellationToken)
            .ConfigureAwait(false);
        return true;
    }
}
