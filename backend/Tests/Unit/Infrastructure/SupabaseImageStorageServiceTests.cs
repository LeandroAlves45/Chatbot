using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Infrastructure.ExternalServices;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Tests.Unit.Infrastructure;

/// <summary>
/// Verifica o contrato HTTP sem contactar o Supabase real nem expor a secret key.
/// </summary>
public sealed class SupabaseImageStorageServiceTests
{
    private const string SecretKey = "test-secret-key";

    [Fact]
    public async Task SaveAsync_WithValidImage_SendsExpectedStorageRequest()
    {
        // Arrange
        var handler = new RecordingHandler(HttpStatusCode.OK);
        using var client = CreateClient(handler);
        var subject = CreateSubject(client);

        // Act
        await subject.SaveAsync(
            "conversation id/photo #1.png",
            new byte[] { 1, 2, 3 },
            "image/png"
        );

        // Assert
        Assert.Equal(
            new RequestSnapshot(
                HttpMethod.Post,
                "https://project.supabase.co/storage/v1/object/private%20bucket/conversation%20id/photo%20%231.png",
                $"Bearer {SecretKey}",
                SecretKey,
                "false",
                "image/png",
                "010203"
            ),
            handler.Request
        );
    }

    [Fact]
    public async Task SaveAsync_WhenRemoteFails_DoesNotExposeSecret()
    {
        // Arrange
        var handler = new RecordingHandler(HttpStatusCode.Forbidden);
        using var client = CreateClient(handler);
        var subject = CreateSubject(client);

        // Act
        var exception = await Assert.ThrowsAsync<HttpRequestException>(() =>
            subject.SaveAsync(
                "conversation/image.png",
                new byte[] { 1 },
                "image/png"
            )
        );

        // Assert
        Assert.DoesNotContain(SecretKey, exception.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task DownloadAsync_WhenObjectExists_ReturnsBytesAndContentType()
    {
        // Arrange
        var handler = new RecordingHandler(
            HttpStatusCode.OK,
            new byte[] { 4, 5, 6 },
            "image/webp"
        );
        using var client = CreateClient(handler);

        // Act
        var result = await CreateSubject(client).DownloadAsync("conversation/image.webp");

        // Assert
        Assert.Equal(
            ("040506", "image/webp"),
            (
                Convert.ToHexString(result?.Content.ToArray() ?? []),
                result?.ContentType
            )
        );
    }

    [Fact]
    public async Task DownloadAsync_WhenObjectDoesNotExist_ReturnsNull()
    {
        // Arrange
        var handler = new RecordingHandler(HttpStatusCode.NotFound);
        using var client = CreateClient(handler);

        // Act
        var result = await CreateSubject(client).DownloadAsync("missing.png");

        // Assert
        Assert.Null(result);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task DownloadAsync_WhenRemoteFails_DoesNotExposeRemoteBody(HttpStatusCode statusCode)
    {
        // Arrange
        var handler = new RecordingHandler(
            statusCode,
            "remote-secret-body"u8.ToArray(),
            "text/plain"
        );
        using var client = CreateClient(handler);

        // Act
        var exception = await Assert.ThrowsAsync<HttpRequestException>(() =>
            CreateSubject(client).DownloadAsync("conversation/image.png")
        );

        // Assert
        Assert.DoesNotContain("remote-secret-body", exception.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task DeleteAsync_WithObject_SendsPrefixInJsonBody()
    {
        // Arrange
        var handler = new RecordingHandler(HttpStatusCode.OK);
        using var client = CreateClient(handler);

        // Act
        await CreateSubject(client).DeleteAsync("conversation/image.png");

        // Assert
        using var body = JsonDocument.Parse(
            Convert.FromHexString(handler.Request!.Body));
        Assert.Equal(
            "conversation/image.png",
            body.RootElement.GetProperty("prefixes")[0].GetString()
        );
    }

    [Fact]
    public async Task DeleteAsync_WhenObjectDoesNotExist_CompletesSuccessfully()
    {
        // Arrange
        var handler = new RecordingHandler(HttpStatusCode.NotFound);
        using var client = CreateClient(handler);

        // Act
        var exception = await Record.ExceptionAsync(() =>
            CreateSubject(client).DeleteAsync("missing.png")
        );

        // Assert
        Assert.Null(exception);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task DeleteAsync_WhenRemoteFails_DoesNotExposeSecret(HttpStatusCode statusCode)
    {
        // Arrange
        var handler = new RecordingHandler(statusCode);
        using var client = CreateClient(handler);

        // Act
        var exception = await Assert.ThrowsAsync<HttpRequestException>(() =>
            CreateSubject(client).DeleteAsync("conversation/image.png")
        );

        // Assert
        Assert.DoesNotContain(SecretKey, exception.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("save")]
    [InlineData("download")]
    [InlineData("delete")]
    public async Task Operation_WhenCancelled_PropagatesCancellation(string operation)
    {
        // Arrange
        var handler = new BlockingHandler();
        using var client = CreateClient(handler);
        var subject = CreateSubject(client);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        Task action = operation switch
        {
            "save" => subject.SaveAsync(
                "image.png",
                new byte[] { 1 },
                "image/png",
                cts.Token
            ),
            "download" => subject.DownloadAsync("image.png", cts.Token),
            "delete" => subject.DeleteAsync("image.png", cts.Token),
            _ => throw new ArgumentOutOfRangeException(nameof(operation))
        };

        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => action);
    }

    private static HttpClient CreateClient(HttpMessageHandler handler) => new(handler)
    {
        BaseAddress = new Uri("https://project.supabase.co/"),
    };

    private static SupabaseImageStorageService CreateSubject(HttpClient client) => new(
        client,
        Options.Create(new SupabaseStorageOptions
        {
            SupabaseUrl = "https://project.supabase.co",
            SecretKey = SecretKey,
            Bucket = "private bucket"
        }),
        NullLogger<SupabaseImageStorageService>.Instance
    );

    private sealed record RequestSnapshot(
        HttpMethod Method,
        string Url,
        string? Authorization,
        string? ApiKey,
        string? Upsert,
        string? ContentType,
        string Body
    );

    private sealed class RecordingHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _statusCode;
        private readonly byte[] _responseBody;
        private readonly string _responseContentType;

        public RecordingHandler(
            HttpStatusCode statusCode,
            byte[]? responseBody = null,
            string responseContentType = "application/json")
        {
            _statusCode = statusCode;
            _responseBody = responseBody ?? [];
            _responseContentType = responseContentType;
        }

        public RequestSnapshot? Request { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            var body = request.Content is null
                ? []
                : await request.Content.ReadAsByteArrayAsync(cancellationToken);

            Request = new RequestSnapshot(
                request.Method,
                request.RequestUri!.AbsoluteUri,
                request.Headers.Authorization?.ToString(),
                request.Headers.TryGetValues("apikey", out var apiKeys)
                    ? apiKeys.Single()
                    : null,
                request.Headers.TryGetValues("x-upsert", out var upserts)
                    ? upserts.Single()
                    : null,
                request.Content?.Headers.ContentType?.MediaType,
                Convert.ToHexString(body)
            );

            var response = new HttpResponseMessage(_statusCode)
            {
                Content = new ByteArrayContent(_responseBody)
            };
            response.Content.Headers.ContentType = MediaTypeHeaderValue.Parse(
                _responseContentType
            );
            return response;
        }
    }

    private sealed class BlockingHandler : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            throw new InvalidOperationException("Unreachable");
        }
    }
}
