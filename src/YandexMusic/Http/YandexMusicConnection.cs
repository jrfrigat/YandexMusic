using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using YandexMusic.Authentication;
using YandexMusic.Serialization;

namespace YandexMusic.Http;

/// <summary>
/// The default <see cref="IYandexMusicConnection"/> implementation over a single
/// <see cref="HttpClient"/> and the client's <see cref="IAuthSession"/>.
/// </summary>
internal sealed class YandexMusicConnection : IYandexMusicConnection
{
    private readonly HttpClient _httpClient;
    private readonly IAuthSession _authSession;

    /// <summary>Initializes a new connection.</summary>
    /// <param name="httpClient">The HTTP client used to send requests.</param>
    /// <param name="authSession">The session that supplies the access token and device identity.</param>
    public YandexMusicConnection(HttpClient httpClient, IAuthSession authSession)
    {
        _httpClient = httpClient;
        _authSession = authSession;
    }

    /// <inheritdoc />
    public Task<T?> GetAsync<T>(string relativeUrl, CancellationToken cancellationToken)
        => SendForResultAsync<T>(HttpMethod.Get, relativeUrl, content: null, headers: null, cancellationToken);

    /// <inheritdoc />
    public Task<T?> GetAsync<T>(string relativeUrl, IReadOnlyDictionary<string, string>? headers, CancellationToken cancellationToken)
        => SendForResultAsync<T>(HttpMethod.Get, relativeUrl, content: null, headers, cancellationToken);

    /// <inheritdoc />
    public Task<T?> PostAsync<T>(string relativeUrl, HttpContent? content, CancellationToken cancellationToken)
        => SendForResultAsync<T>(HttpMethod.Post, relativeUrl, content, headers: null, cancellationToken);

    /// <inheritdoc />
    public Task<T?> PostAsync<T>(string relativeUrl, HttpContent? content, IReadOnlyDictionary<string, string>? headers, CancellationToken cancellationToken)
        => SendForResultAsync<T>(HttpMethod.Post, relativeUrl, content, headers, cancellationToken);

    /// <inheritdoc />
    public Task<T?> PutAsync<T>(string relativeUrl, HttpContent? content, CancellationToken cancellationToken)
        => SendForResultAsync<T>(HttpMethod.Put, relativeUrl, content, headers: null, cancellationToken);

    /// <inheritdoc />
    public Task<T?> DeleteAsync<T>(string relativeUrl, HttpContent? content, CancellationToken cancellationToken)
        => SendForResultAsync<T>(HttpMethod.Delete, relativeUrl, content, headers: null, cancellationToken);

    /// <inheritdoc />
    public async Task<T?> UploadAsync<T>(
        string relativeUrl,
        string field,
        string fileName,
        Stream content,
        bool withAuthorization,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(relativeUrl);
        ArgumentException.ThrowIfNullOrWhiteSpace(field);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentNullException.ThrowIfNull(content);

        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);

        using var partContent = new ByteArrayContent(buffer.ToArray());
        partContent.Headers.ContentType = new MediaTypeHeaderValue(GetContentType(fileName));

        using var form = new MultipartFormDataContent();
        form.Add(partContent, field, fileName);

        using var request = CreateRequest(HttpMethod.Post, relativeUrl, form, headers: null, withAuthorization);
        using var response = await _httpClient
            .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);

        var payload = await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw CreateApiException(response, payload);
        }

        return ParsePayload<T>(payload, response.StatusCode);
    }

    /// <inheritdoc />
    public Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, HttpCompletionOption completionOption, CancellationToken cancellationToken)
    {
        ApplyAuthentication(request);
        return _httpClient.SendAsync(request, completionOption, cancellationToken);
    }

    private async Task<T?> SendForResultAsync<T>(HttpMethod method, string relativeUrl, HttpContent? content, IReadOnlyDictionary<string, string>? headers, CancellationToken cancellationToken)
    {
        using var request = CreateRequest(method, relativeUrl, content, headers, withAuthorization: true);
        using var response = await _httpClient
            .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);

        var payload = await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw CreateApiException(response, payload);
        }

        return ParsePayload<T>(payload, response.StatusCode);
    }

    private static T? ParsePayload<T>(byte[] payload, System.Net.HttpStatusCode statusCode)
    {
        // A 204 or an empty body is a valid answer for endpoints whose result is "done".
        if (payload.Length == 0)
        {
            return default;
        }

        try
        {
            using var document = JsonDocument.Parse(payload);
            var root = document.RootElement;

            // The API occasionally answers with the payload at the root (most often an array)
            // instead of the usual { invocationInfo, result } envelope. Only treat an object as an
            // envelope when it actually carries envelope members; everything else is the result.
            var isEnvelope = root.ValueKind == JsonValueKind.Object && IsEnvelope(root);
            if (isEnvelope)
            {
                var envelope = JsonSerializer.Deserialize(payload, YandexMusicJson.ResponseInfo<T>());
                if (envelope?.Error is { } error)
                {
                    throw new YandexMusicApiException(
                        statusCode,
                        error,
                        rawResponse: Encoding.UTF8.GetString(payload));
                }

                return envelope is null ? default : envelope.Result;
            }

            if (typeof(T) == typeof(JsonElement))
            {
                return (T)(object)root.Clone();
            }

            return JsonSerializer.Deserialize(payload, YandexMusicJson.TypeInfo<T>());
        }
        catch (JsonException ex)
        {
            throw new YandexMusicSerializationException("Failed to deserialize the Yandex Music API response.", ex);
        }
    }

    private static bool IsEnvelope(JsonElement root)
    {
        if (root.TryGetProperty("error", out _) || root.TryGetProperty("invocationInfo", out _))
        {
            return true;
        }

        return root.TryGetProperty("result", out var result) && result.ValueKind != JsonValueKind.Null;
    }

    private HttpRequestMessage CreateRequest(
        HttpMethod method,
        string relativeUrl,
        HttpContent? content,
        IReadOnlyDictionary<string, string>? headers,
        bool withAuthorization)
    {
        // Resolve relative paths against the client's configured base address (YandexMusicClientOptions.ApiBaseUri,
        // or the API host by default). An already-absolute HTTP(S) URL (for example a signed media URL) is
        // used as-is. Only http/https counts as absolute: on Unix a leading-slash path such as
        // "/users/1/playlists/2" is parsed by Uri as an absolute file:// URI (on Windows it is relative),
        // so an unqualified UriKind.Absolute check would send requests to file:// in Linux containers and
        // throw "The 'file' scheme is not supported".
        var uri = Uri.TryCreate(relativeUrl, UriKind.Absolute, out var absolute)
                  && (absolute.Scheme == Uri.UriSchemeHttp || absolute.Scheme == Uri.UriSchemeHttps)
            ? absolute
            : new Uri(_httpClient.BaseAddress ?? new Uri(YandexMusicHosts.Api), relativeUrl);

        var request = new HttpRequestMessage(method, uri) { Content = content };
        if (withAuthorization)
        {
            ApplyAuthentication(request);
        }

        if (headers is not null)
        {
            // A per-request header replaces the default of the same name rather than adding a second
            // value: the file-info signature is bound to one exact X-Yandex-Music-Client, and the
            // server rejects "desktop-client, device-id" with 403.
            foreach (var header in headers)
            {
                request.Headers.Remove(header.Key);
                request.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }
        }

        return request;
    }

    private void ApplyAuthentication(HttpRequestMessage request)
    {
        if (!string.IsNullOrEmpty(_authSession.AccessToken))
        {
            request.Headers.TryAddWithoutValidation(YandexMusicHeaders.Authorization, "OAuth " + _authSession.AccessToken);
        }

        request.Headers.TryAddWithoutValidation(YandexMusicHeaders.Client, _authSession.DeviceId);
    }

    private static YandexMusicApiException CreateApiException(HttpResponseMessage response, byte[] payload)
    {
        var raw = payload.Length > 0 ? Encoding.UTF8.GetString(payload) : null;

        ApiError? error = null;
        if (!string.IsNullOrWhiteSpace(raw))
        {
            try
            {
                error = JsonSerializer.Deserialize(raw, YandexMusicJson.TypeInfo<ErrorEnvelope>())?.Error;
            }
            catch (JsonException)
            {
                // The body is not a structured error envelope - keep the raw text only.
            }
        }

        return new YandexMusicApiException(response.StatusCode, error, raw);
    }

    private static string GetContentType(string fileName)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        return extension switch
        {
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            ".bmp" => "image/bmp",
            ".mp3" => "audio/mpeg",
            ".flac" => "audio/flac",
            ".m4a" => "audio/mp4",
            ".aac" => "audio/aac",
            ".wav" => "audio/wav",
            ".ogg" => "audio/ogg",
            _ => "application/octet-stream",
        };
    }
}
