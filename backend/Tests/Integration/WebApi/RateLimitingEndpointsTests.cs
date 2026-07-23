using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Application.DTOs;
using Domain.Entities;
using Microsoft.AspNetCore.Mvc.Testing;
using Moq;

namespace Tests.Integration.WebApi;

[Collection(WebApiIntegrationCollection.Name)]
public sealed class RateLimitingEndpointsTests
{
    [Fact]
    public async Task SendMessage_OnEleventhRequest_ReturnsTooManyRequestsWithRetryAfter()
    {
        // Arrange
        using var factory = new ConversationEndpointsFactory();
        var conversation = CreateConversation();
        factory.Repository
            .Setup(repo => repo.GetByIdWithMessagesAsync(
                conversation.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(conversation);
        factory.AnthropicService
            .Setup(service => service.StreamClaudeAsync(
                It.IsAny<IReadOnlyList<Message>>(),
                It.IsAny<CancellationToken>()))
            .Returns(StreamSingleChunk());
        using var client = factory.CreateClient(CreateClientOptions());

        // Act
        var result = await SendMessagesAsync(client, conversation.Id, count: 11);

        // Assert
        Assert.Equal(
            (HttpStatusCode.TooManyRequests, true),
            (result.StatusCode, result.Headers.RetryAfter is not null));
    }

    [Fact]
    public async Task Upload_OnTwentyFirstRequest_ReturnsTooManyRequests()
    {
        // Arrange
        using var factory = new ConversationEndpointsFactory();
        var conversation = CreateConversation();
        SetupValidUpload(factory, conversation);
        using var client = factory.CreateClient(CreateClientOptions());

        // Act
        var response = await SendUploadsAsync(client, conversation.Id, count: 21);

        // Assert
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    private static async Task<HttpResponseMessage> SendMessagesAsync(
        HttpClient client,
        Guid conversationId,
        int count)
    {
        HttpResponseMessage? response = null;
        for (var index = 0; index < count; index++)
        {
            response?.Dispose();
            response = await client.PostAsJsonAsync(
                $"/api/conversations/{conversationId}/messages",
                new SendMessageRequest($"Question {index}", null));
        }
        return response!;
    }

    private static async Task<HttpResponseMessage> SendUploadsAsync(
        HttpClient client,
        Guid conversationId,
        int count)
    {
        HttpResponseMessage? response = null;
        for (var index = 0; index < count; index++)
        {
            response?.Dispose();
            using var multipart = new MultipartFormDataContent();
            var file = new ByteArrayContent(
                new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });
            file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            multipart.Add(file, "file", $"image_{index}.png");
            response = await client.PostAsync(
                $"/api/conversations/{conversationId}/attachments",
                multipart);
        }
        return response!;
    }

    private static async IAsyncEnumerable<string> StreamSingleChunk()
    {
        await Task.Yield();
        yield return "ok";
    }

    private static WebApplicationFactoryClientOptions CreateClientOptions() => new()
    {
        AllowAutoRedirect = false,
        BaseAddress = new Uri("http://localhost"),
    };

    private static Conversation CreateConversation() => new()
    {
        Id = Guid.NewGuid(),
        UserId = Domain.Constants.DefaultUser.Id,
        Title = "Rate limit",
        CreatedAt = DateTime.UtcNow.AddMinutes(-1),
        UpdatedAt = DateTime.UtcNow
    };

    private static void SetupValidUpload(
        ConversationEndpointsFactory factory,
        Conversation conversation)
    {
        factory.Repository
            .Setup(repo => repo.GetByIdAsync(
                conversation.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(conversation);
        factory.AttachmentRepository
            .Setup(repo => repo.GetTotalSizeAsync(
                conversation.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);
        factory.ImageContentValidator
            .Setup(service => service.ReadAndValidateAsync(
                It.IsAny<Stream>(),
                "image/png",
                It.IsAny<long>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new byte[] { 1 });
        factory.ImageStorageService
            .Setup(service => service.SaveAsync(
                It.IsAny<string>(),
                It.IsAny<ReadOnlyMemory<byte>>(),
                "image/png",
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }
}

