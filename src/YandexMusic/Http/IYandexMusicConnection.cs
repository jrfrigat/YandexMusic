namespace YandexMusic.Http;

/// <summary>
/// The low-level request engine shared by all endpoint groups. It builds requests against the
/// Yandex Music API, applies authentication, sends them, unwraps the response envelope and maps
/// failures to typed exceptions. A single connection is reused for the lifetime of the client.
/// </summary>
internal interface IYandexMusicConnection
{
    /// <summary>Sends a <c>GET</c> request and returns the unwrapped <c>result</c> payload.</summary>
    /// <typeparam name="T">The payload type.</typeparam>
    /// <param name="relativeUrl">A path relative to the API host, or an absolute URL.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The deserialized result, or <see langword="null"/> when the API returns no result.</returns>
    Task<T?> GetAsync<T>(string relativeUrl, CancellationToken cancellationToken);

    /// <summary>Sends a <c>GET</c> request with extra request headers and returns the unwrapped payload.</summary>
    /// <typeparam name="T">The payload type.</typeparam>
    /// <param name="relativeUrl">A path relative to the API host, or an absolute URL.</param>
    /// <param name="headers">Additional request headers, or <see langword="null"/>.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The deserialized result, or <see langword="null"/> when the API returns no result.</returns>
    Task<T?> GetAsync<T>(string relativeUrl, IReadOnlyDictionary<string, string>? headers, CancellationToken cancellationToken);

    /// <summary>Sends a <c>POST</c> request and returns the unwrapped <c>result</c> payload.</summary>
    /// <typeparam name="T">The payload type.</typeparam>
    /// <param name="relativeUrl">A path relative to the API host, or an absolute URL.</param>
    /// <param name="content">The request body, or <see langword="null"/>.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The deserialized result, or <see langword="null"/> when the API returns no result.</returns>
    Task<T?> PostAsync<T>(string relativeUrl, HttpContent? content, CancellationToken cancellationToken);

    /// <summary>Sends a <c>POST</c> request with extra request headers and returns the unwrapped payload.</summary>
    /// <typeparam name="T">The payload type.</typeparam>
    /// <param name="relativeUrl">A path relative to the API host, or an absolute URL.</param>
    /// <param name="content">The request body, or <see langword="null"/>.</param>
    /// <param name="headers">Additional request headers, or <see langword="null"/>.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The deserialized result, or <see langword="null"/> when the API returns no result.</returns>
    Task<T?> PostAsync<T>(string relativeUrl, HttpContent? content, IReadOnlyDictionary<string, string>? headers, CancellationToken cancellationToken);

    /// <summary>Sends a <c>PUT</c> request and returns the unwrapped <c>result</c> payload.</summary>
    /// <typeparam name="T">The payload type.</typeparam>
    /// <param name="relativeUrl">A path relative to the API host, or an absolute URL.</param>
    /// <param name="content">The request body, or <see langword="null"/>.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The deserialized result, or <see langword="null"/> when the API returns no result.</returns>
    Task<T?> PutAsync<T>(string relativeUrl, HttpContent? content, CancellationToken cancellationToken);

    /// <summary>Sends a <c>DELETE</c> request and returns the unwrapped <c>result</c> payload.</summary>
    /// <typeparam name="T">The payload type.</typeparam>
    /// <param name="relativeUrl">A path relative to the API host, or an absolute URL.</param>
    /// <param name="content">The request body, or <see langword="null"/>.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The deserialized result, or <see langword="null"/> when the API returns no result.</returns>
    Task<T?> DeleteAsync<T>(string relativeUrl, HttpContent? content, CancellationToken cancellationToken);

    /// <summary>
    /// Sends a <c>multipart/form-data</c> <c>POST</c> with one file field and returns the unwrapped
    /// payload. The file is read into memory before sending, as the API requires a complete part.
    /// </summary>
    /// <typeparam name="T">The payload type.</typeparam>
    /// <param name="relativeUrl">A path relative to the API host, or an absolute URL.</param>
    /// <param name="field">The name of the form field carrying the file.</param>
    /// <param name="fileName">The file name sent in the part headers and used to pick the content type.</param>
    /// <param name="content">The file content, read from its current position.</param>
    /// <param name="withAuthorization">
    /// Whether to attach the token and client headers. Turned off for signed upload URLs outside the API.
    /// </param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The deserialized result, or <see langword="null"/> when the API returns no result.</returns>
    Task<T?> UploadAsync<T>(
        string relativeUrl,
        string field,
        string fileName,
        Stream content,
        bool withAuthorization,
        CancellationToken cancellationToken);

    /// <summary>Sends a raw request and returns the response without unwrapping or disposing it.</summary>
    /// <param name="request">The request to send. Authentication headers are applied automatically.</param>
    /// <param name="completionOption">When the operation should complete.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The HTTP response message.</returns>
    Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, HttpCompletionOption completionOption, CancellationToken cancellationToken);
}
