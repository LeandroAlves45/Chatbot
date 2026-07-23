using System.Net;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using Application.DTOs;
using Domain.Entities;
using Domain.Interfaces;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace Tests.Integration.WebApi;

[Collection(WebApiIntegrationCollection.Name)]
public sealed class StreamingConcurrencyEndpointTests
{
    [Fact]
    public async Task SendMessage_WithTwoActiveStreams_RejectsThirdStream()
    {
        // Arrange
        using var baseFactory = new ConversationEndpointsFactory();
        var conversationId = Guid.NewGuid();
        baseFactory.Repository
            .Setup(repo => repo.GetByIdWithMessagesAsync(
                conversationId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => CreateConversation(conversationId));
        var controlledService = new ControlledAnthropicService();
        using var factory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IAnthropicService>();
                services.AddSingleton<IAnthropicService>(controlledService);
            });
        });
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("http://localhost"),
        });

        var firstTask = StartStreamAsync(client, conversationId, "first");
        var secondTask = StartStreamAsync(client, conversationId, "second");
        await controlledService.TwoStreamsEntered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var third = await client.PostAsJsonAsync(
            $"/api/conversations/{conversationId}/messages",
            new SendMessageRequest("third", null)
        );
        controlledService.Release.TrySetResult();
        using var first = await firstTask;
        using var second = await secondTask;

        // Assert
        Assert.Equal(HttpStatusCode.TooManyRequests, third.StatusCode);
    }

    private static async Task<HttpResponseMessage> StartStreamAsync(
        HttpClient client,
        Guid conversationId,
        string content
    )
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/conversations/{conversationId}/messages"
        )
        {
            Content = JsonContent.Create(new SendMessageRequest(content, null))
        };
        return await client.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead
        );
    }

    private static Conversation CreateConversation(Guid conversationId) => new()
    {
        Id = conversationId,
        UserId = Domain.Constants.DefaultUser.Id,
        Title = "Concurrency",
        CreatedAt = DateTime.UtcNow.AddMinutes(-1),
        UpdatedAt = DateTime.UtcNow
    };

    private sealed class ControlledAnthropicService : IAnthropicService
    {
        private int _entered;

        public TaskCompletionSource TwoStreamsEntered { get; } = new(
            TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource Release { get; } = new(
            TaskCreationOptions.RunContinuationsAsynchronously);

        public async IAsyncEnumerable<string> StreamClaudeAsync(
            IReadOnlyList<Message> messages,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            if (Interlocked.Increment(ref _entered) == 2)
                TwoStreamsEntered.TrySetResult();

            yield return "started";
            await Release.Task.WaitAsync(cancellationToken);
            yield return "done";
        }
    }
}
