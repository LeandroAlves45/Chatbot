using Xunit;
using Moq;
using Application.Abstractions;
using Application.Common;
using Application.UseCases;
using Application.DTOs;
using Domain.Interfaces;
using Domain.Entities;

namespace Tests.Unit.UseCases;

public class GetMessagesUseCaseTests
{
    [Fact]
    public async Task ExecuteAsync_ReturnsResultFailure_ForANonExistentConversation()
    {
        // Arrange -> Cria um mock do IConversationRepository e do Cache
        var mockRepo = new Mock<IConversationRepository>();
        var mockCache = new Mock<ICacheService>();

        var conversationId = Guid.NewGuid();

        // Setup do Cache força cache miss
        mockCache.Setup(cache => cache.GetAsync<IReadOnlyList<MessageResponse>>(
            CacheKeys.ConversationsMessages(conversationId),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<MessageResponse>?)null);

        // Setup do GetByIdWithMessagesAsync para retornar null, simulando que a conversa não existe
        mockRepo.Setup(repo => repo.GetByIdWithMessagesAsync(
            conversationId,
            It.IsAny<CancellationToken>()))
            .ReturnsAsync((Conversation?)null);

        // Mock do UseCase
        var mockUseCase = new GetMessagesUseCase(mockRepo.Object, mockCache.Object);

        // Act
        var result = await mockUseCase.ExecuteAsync(
            conversationId,
            CancellationToken.None
        );

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains("Conversation not found", result.ErrorMessage);
    }

    [Fact]
    public async Task ExecuteAsync_WithExistingConversation_ReturnsMessageFromRepository()
    {
        // Arrange -> Cria uma conversa com 3 mensagens, cada uma com CreatedAt distinto
        // e crescente, para o teste de ordenação ser determinístico
        var conversationId = Guid.NewGuid();
        var now = DateTime.UtcNow;
        var conversation = new Conversation
        {
            Id = conversationId,
            UserId = Guid.NewGuid(),
            Title = "Conversation 1",
            Messages = new List<Message>
            {
                new Message
                {
                    Id = Guid.NewGuid(),
                    ConversationId = conversationId,
                    Role = "user",
                    Content = "Hello",
                    ImageUrl = null,
                    CreatedAt = now
                },
                new Message
                {
                    Id = Guid.NewGuid(),
                    ConversationId = conversationId,
                    Role = "assistant",
                    Content = "Hi, how are you?",
                    ImageUrl = null,
                    CreatedAt = now.AddSeconds(1)
                },
                new Message
                {
                    Id = Guid.NewGuid(),
                    ConversationId = conversationId,
                    Role = "user",
                    Content = "Hi",
                    ImageUrl = null,
                    CreatedAt = now.AddSeconds(2)
                }
            },
        };

        // Mock do IMessageRepository e do Cache
        var mockRepo = new Mock<IConversationRepository>();
        var mockCache = new Mock<ICacheService>();

        // Setup do Cache força cache miss
        mockCache.Setup(cache => cache.GetAsync<IReadOnlyList<MessageResponse>>(
            CacheKeys.ConversationsMessages(conversation.Id),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<MessageResponse>?)null);

        // Setup do GetByWithMessagesAsync para retornar a conversa
        mockRepo.Setup(repo => repo.GetByIdWithMessagesAsync(
            conversation.Id,
            It.IsAny<CancellationToken>()))
            .ReturnsAsync(conversation);

        // Mock do UseCase
        var mockUseCase = new GetMessagesUseCase(mockRepo.Object, mockCache.Object);

        // Act
        var result = await mockUseCase.ExecuteAsync(
            conversation.Id,
            CancellationToken.None
        );

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value); // Informa o compilador e o teste que o Value não é nulo daqui para a frente
        Assert.Equal(3, result.Value.Count);
        // A primeira mensagem devolvida tem de ser a mais antiga
        Assert.Equal("Hello", result.Value[0].Content);
        Assert.Equal("Hi", result.Value[2].Content);
    }
}
