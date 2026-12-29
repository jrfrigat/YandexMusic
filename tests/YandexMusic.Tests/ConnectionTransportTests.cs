using System.Net;
using System.Text;
using YandexMusic.Authentication;
using YandexMusic.Http;
using YandexMusic.Models.Playlists;
using Xunit;

namespace YandexMusic.Tests;

/// <summary>
/// Verifies the response handling of the shared connection: empty and 204 answers are not errors,
/// bare JSON arrays and objects are accepted as results, and multipart uploads carry the file with
/// or without authentication as requested.
/// </summary>
public sealed class ConnectionTransportTests
{
    [Fact]
    public async Task EmptyNoContentAnswer_ReturnsNullInsteadOfThrowing()
    {
        using var handler = new StubHandler(HttpStatusCode.NoContent, []);
        var connection = CreateConnection(handler, authenticated: true);

        var result = await connection.PostAsync<string>("/wheel/feedbacks", null, CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task RootArray_IsAcceptedAsTheResult()
    {
        using var handler = new StubHandler(
            HttpStatusCode.OK,
            Encoding.UTF8.GetBytes("""[{"uid":1,"kind":2,"title":"Mix"}]"""));
        var connection = CreateConnection(handler, authenticated: false);

        var result = await connection.GetAsync<List<Playlist>>("/playlists", CancellationToken.None);

        var playlist = Assert.Single(result!);
        Assert.Equal("Mix", playlist.Title);
    }

    [Fact]
    public async Task RootObjectWithoutEnvelope_IsAcceptedAsTheResult()
    {
        using var handler = new StubHandler(
            HttpStatusCode.OK,
            Encoding.UTF8.GetBytes("""{"uid":1,"kind":2,"title":"Mix"}"""));
        var connection = CreateConnection(handler, authenticated: false);

        var playlist = await connection.GetAsync<Playlist>("/playlist/1:2", CancellationToken.None);

        Assert.NotNull(playlist);
        Assert.Equal("Mix", playlist!.Title);
    }

    [Fact]
    public async Task EnvelopeError_OnSuccessStatus_StillThrows()
    {
        using var handler = new StubHandler(
            HttpStatusCode.OK,
            Encoding.UTF8.GetBytes("""{"error":{"name":"not-found","message":"missing"}}"""));
        var connection = CreateConnection(handler, authenticated: false);

        var exception = await Assert.ThrowsAsync<YandexMusicApiException>(
            () => connection.GetAsync<Playlist>("/playlist/1:2", CancellationToken.None));

        Assert.Equal(HttpStatusCode.OK, exception.StatusCode);
        Assert.Equal("not-found", exception.Error?.Name);
    }

    [Fact]
    public async Task Upload_SendsMultipartWithTheFileAndOptionalAuthorization()
    {
        using var handler = new StubHandler(
            HttpStatusCode.OK,
            Encoding.UTF8.GetBytes("""{"result":{"uid":1,"kind":2,"title":"Covered"}}"""));
        var connection = CreateConnection(handler, authenticated: true);

        await using var image = new MemoryStream([1, 2, 3, 4]);
        var playlist = await connection.UploadAsync<Playlist>(
            "/users/1/playlists/2/cover/upload",
            "image",
            "cover.png",
            image,
            withAuthorization: true,
            CancellationToken.None);

        Assert.Equal("Covered", playlist!.Title);
        Assert.NotNull(handler.Request);
        Assert.Equal(["OAuth token-1"], handler.Request!.Headers.GetValues("Authorization"));
        Assert.Equal("image", handler.UploadField);
        Assert.Equal("cover.png", handler.UploadFileName);
        Assert.Equal("image/png", handler.UploadContentType);
        Assert.Equal(new byte[] { 1, 2, 3, 4 }, handler.UploadBytes);
    }

    [Fact]
    public async Task Upload_ToExternalUrlWithoutAuthorization_OmitsTokenAndClientHeaders()
    {
        using var handler = new StubHandler(HttpStatusCode.OK, []);
        var connection = CreateConnection(handler, authenticated: true);

        await using var audio = new MemoryStream([9, 8, 7]);
        await connection.UploadAsync<string>(
            "https://upload.example.net/target",
            "file",
            "song.mp3",
            audio,
            withAuthorization: false,
            CancellationToken.None);

        Assert.NotNull(handler.Request);
        Assert.Equal("https://upload.example.net/target", handler.Request!.RequestUri!.ToString());
        Assert.False(handler.Request.Headers.Contains("Authorization"));
        Assert.False(handler.Request.Headers.Contains("X-Yandex-Music-Client"));
    }

    private static YandexMusicConnection CreateConnection(HttpMessageHandler handler, bool authenticated)
    {
        var session = new AuthSession("device-1");
        if (authenticated)
        {
            session.SetAccessToken("token-1");
        }

        var http = new HttpClient(handler, disposeHandler: false)
        {
            BaseAddress = new Uri("https://api.music.yandex.net"),
        };

        return new YandexMusicConnection(http, session);
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _statusCode;
        private readonly byte[] _body;

        public StubHandler(HttpStatusCode statusCode, byte[] body)
        {
            _statusCode = statusCode;
            _body = body;
        }

        public HttpRequestMessage? Request { get; private set; }

        public string? UploadField { get; private set; }

        public string? UploadFileName { get; private set; }

        public string? UploadContentType { get; private set; }

        public byte[]? UploadBytes { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            if (request.Content is MultipartFormDataContent multipart)
            {
                var part = Assert.Single(multipart);
                UploadField = part.Headers.ContentDisposition?.Name?.Trim('"');
                UploadFileName = part.Headers.ContentDisposition?.FileName?.Trim('"');
                UploadContentType = part.Headers.ContentType?.MediaType;
                UploadBytes = await part.ReadAsByteArrayAsync(cancellationToken);
            }

            var response = new HttpResponseMessage(_statusCode)
            {
                Content = new ByteArrayContent(_body),
            };
            response.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");
            return response;
        }
    }
}
