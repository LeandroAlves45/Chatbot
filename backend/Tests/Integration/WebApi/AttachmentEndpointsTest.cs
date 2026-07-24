using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Application.DTOs;
using Domain.Constants;
using Domain.Entities;
using Domain.Interfaces;
using Microsoft.AspNetCore.Mvc.Testing;
using Moq;

namespace Tests.Integration.WebApi;

/// <summary>
/// Exercita autenticação, multipart, ownership e cache do conteúdo privado.
/// </summary>
[Collection(WebApiIntegrationCollection.Name)]
public sealed class AttachmentEndpointsTest
{
    [Fact]
    public async Task Upload_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        using var factory = new ConversationEndpointsFactory(authenticatedSubject: null);
        using var client = factory.CreateClient(CreateClientOptions());
        using var multipart = CreateMultipart(CreatePng());

        // Act
        var response = await client.PostAsync(
            $"/api/conversations/{Guid.NewGuid()}/attachments",
            multipart
        );

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Download_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        using var factory = new ConversationEndpointsFactory(authenticatedSubject: null);
        using var client = factory.CreateClient(CreateClientOptions());

        // Act
        var response = await client.GetAsync(
            $"/api/conversations/{Guid.NewGuid()}/attachments/{Guid.NewGuid()}"
        );

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Download_WhenAttachmentBelongsToAnotherConversation_ReturnsNotFound()
    {
        // Arrange
        using var factory = new ConversationEndpointsFactory();
        var attachment = CreateAttachment(Guid.NewGuid());
        factory.AttachmentRepository
            .Setup(repository => repository.GetByIdAsync(
                attachment.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(attachment);
        using var client = factory.CreateClient(CreateClientOptions());

        // Act
        var response = await client.GetAsync(
            $"/api/conversations/{Guid.NewGuid()}/attachments/{attachment.Id}"
        );

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Download_WithOwnedAttachment_ReturnsPrivateNoStoreResponse()
    {
        // Arrange
        using var factory = new ConversationEndpointsFactory();
        var conversationId = Guid.NewGuid();
        var attachment = CreateAttachment(conversationId);
        factory.AttachmentRepository
            .Setup(repository => repository.GetByIdAsync(
                attachment.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(attachment);
        factory.ImageStorageService
            .Setup(service => service.DownloadAsync(
                attachment.StoragePath,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StoredImageContent(CreatePng(), "image/png"));
        using var client = factory.CreateClient(CreateClientOptions());

        // Act
        var response = await client.GetAsync(
            $"/api/conversations/{conversationId}/attachments/{attachment.Id}"
        );

        // Assert
        Assert.Equal(
            (HttpStatusCode.OK, true, true, "image/png"),
            (
                response.StatusCode,
                response.Headers.CacheControl?.Private ?? false,
                response.Headers.CacheControl?.NoStore ?? false,
                response.Content.Headers.ContentType?.MediaType
            )
        );
    }

    [Fact]
    public async Task Upload_WithInvalidSignature_ReturnsTypedValidationError()
    {
        // Arrange
        using var factory = new ConversationEndpointsFactory();
        var conversation = CreateConversation();
        SetupConversationAndQuota(factory, conversation);
        factory.ImageContentValidator
            .Setup(service => service.ReadAndValidateAsync(
                It.IsAny<Stream>(),
                "image/png",
                It.IsAny<long>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ArgumentException("Invalid signature"));
        using var client = factory.CreateClient(CreateClientOptions());
        using var multipart = CreateMultipart(CreatePng());

        // Act
        var response = await client.PostAsync(
            $"/api/conversations/{conversation.Id}/attachments",
            multipart
        );
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        // Assert
        Assert.Equal(
            (HttpStatusCode.BadRequest, "invalid_attachment"),
            (response.StatusCode, body.RootElement.GetProperty("code").GetString())
        );
    }

    [Fact]
    public async Task Upload_WithValidImage_ReturnsAttachmentIdentityAndPrivateUrl()
    {
        // Arrange
        using var factory = new ConversationEndpointsFactory();
        var conversation = CreateConversation();
        var bytes = CreatePng();
        Attachment? addedAttachment = null;
        SetupConversationAndQuota(factory, conversation);
        factory.ImageContentValidator
            .Setup(service => service.ReadAndValidateAsync(
                It.IsAny<Stream>(),
                "image/png",
                bytes.Length,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(bytes);
        factory.ImageStorageService
            .Setup(service => service.SaveAsync(
                It.IsAny<string>(),
                It.IsAny<ReadOnlyMemory<byte>>(),
                "image/png",
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        factory.AttachmentRepository
            .Setup(repository => repository.Add(It.IsAny<Attachment>()))
            .Callback<Attachment>(attachment => addedAttachment = attachment);
        using var client = factory.CreateClient(CreateClientOptions());
        using var multipart = CreateMultipart(bytes);

        // Act
        var response = await client.PostAsync(
            $"/api/conversations/{conversation.Id}/attachments",
            multipart
        );
        var body = await response.Content.ReadFromJsonAsync<UploadAttachmentResponse>();

        // Assert
        Assert.Equal(
            (
                HttpStatusCode.OK,
                addedAttachment?.Id,
                $"/api/conversations/{conversation.Id}/attachments/{addedAttachment?.Id}"
            ),
            (response.StatusCode, body?.AttachmentId, body?.ImageUrl)
        );
    }

    [Fact]
    public async Task SendMessage_WithNullContent_ReturnsBadRequestBeforeUseCase()
    {
        // Arrange
        using var factory = new ConversationEndpointsFactory();
        using var client = factory.CreateClient(CreateClientOptions());
        using var content = new StringContent(
            "{\"content\": null,\"attachmentId\": null}",
            System.Text.Encoding.UTF8,
            "application/json"
        );

        // Act
        var response = await client.PostAsync(
            $"/api/conversations/{Guid.NewGuid()}/messages",
            content
        );

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task SendMessage_WithAttachmentOnly_ReturnsSuccessfulSseStream()
    {
        // Arrange
        using var factory = new ConversationEndpointsFactory();
        var conversation = CreateConversation();
        var attachment = CreateAttachment(conversation.Id);
        factory.Repository
            .Setup(repository => repository.GetByIdWithMessagesAsync(
                conversation.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(conversation);
        factory.AttachmentRepository
            .Setup(repository => repository.GetAvailableAsync(
                attachment.Id,
                conversation.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(attachment);
        factory.AnthropicService
            .Setup(service => service.StreamClaudeAsync(
                It.IsAny<IReadOnlyList<Message>>(),
                It.IsAny<CancellationToken>()))
            .Returns(StreamSingleChunk());
        using var client = factory.CreateClient(CreateClientOptions());

        // Act
        var response = await client.PostAsJsonAsync(
            $"/api/conversations/{conversation.Id}/messages",
            new SendMessageRequest(string.Empty, attachment.Id)
        );
        var body = await response.Content.ReadAsStringAsync();

        // Assert
        Assert.Equal(
            (HttpStatusCode.OK, true, true),
            (
                response.StatusCode,
                response.Content.Headers.ContentType?.MediaType == "text/event-stream",
                body.Contains("event: done", StringComparison.Ordinal)
            )
        );
    }

    [Fact]
    public async Task Upload_WithFileExactlyAtLimit_ReachesApplicationValidator()
    {
        // Arrange
        using var factory = new ConversationEndpointsFactory();
        var conversation = CreateConversation();
        var bytes = new byte[ImageAttachmentRules.MaxSizeInBytes];
        SetupConversationAndQuota(factory, conversation);
        factory.ImageContentValidator
            .Setup(service => service.ReadAndValidateAsync(
                It.IsAny<Stream>(),
                "image/png",
                ImageAttachmentRules.MaxSizeInBytes,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(bytes);
        factory.ImageStorageService
            .Setup(service => service.SaveAsync(
                It.IsAny<string>(),
                It.IsAny<ReadOnlyMemory<byte>>(),
                "image/png",
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        using var client = factory.CreateClient(CreateClientOptions());
        using var multipart = CreateMultipart(bytes);

        // Act
        await client.PostAsync(
            $"/api/conversations/{conversation.Id}/attachments",
            multipart
        );

        // Assert
        factory.ImageContentValidator.Verify(
            service => service.ReadAndValidateAsync(
                It.IsAny<Stream>(),
                "image/png",
                ImageAttachmentRules.MaxSizeInBytes,
                It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Fact]
    public async Task Upload_WhenMultipartBodyExceedsConfiguredLimit_ReturnsPayloadTooLarge()
    {
        // Arrange
        using var factory = new ConversationEndpointsFactory();
        using var client = factory.CreateClient(CreateClientOptions());
        var bytes = new byte[ImageAttachmentRules.MaxSizeInBytes + 1024 * 1024 + 1];
        using var multipart = CreateMultipart(bytes);

        // Act
        var response = await client.PostAsync(
            $"/api/conversations/{Guid.NewGuid()}/attachments",
            multipart
        );

        // Assert
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
    }

    private static void SetupConversationAndQuota(
        ConversationEndpointsFactory factory,
        Conversation conversation
    )
    {
        factory.Repository
            .Setup(repository => repository.GetByIdAsync(
                conversation.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(conversation);
        factory.AttachmentRepository
            .Setup(repository => repository.GetTotalSizeAsync(
                conversation.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);
    }

    private static MultipartFormDataContent CreateMultipart(byte[] bytes)
    {
        var multipart = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        multipart.Add(file, "file", "image.png");
        return multipart;
    }

    private static WebApplicationFactoryClientOptions CreateClientOptions() => new()
    {
        AllowAutoRedirect = false,
        BaseAddress = new Uri("https://localhost")
    };

    private static Conversation CreateConversation() => new()
    {
        Id = Guid.NewGuid(),
        UserId = DefaultUser.Id,
        Title = "Conversation",
        CreatedAt = DateTime.UtcNow.AddMinutes(-1),
        UpdatedAt = DateTime.UtcNow
    };

    private static Attachment CreateAttachment(Guid conversationId) => new()
    {
        Id = Guid.NewGuid(),
        ConversationId = conversationId,
        StoragePath = $"{conversationId:N}/{Guid.NewGuid():N}.png",
        ContentType = "image/png",
        SizeInBytes = CreatePng().Length,
        CreatedAt = DateTime.UtcNow
    };

    private static byte[] CreatePng() =>
        [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private static async IAsyncEnumerable<string> StreamSingleChunk()
    {
        await Task.Yield();
        yield return "ok";
    }
}
