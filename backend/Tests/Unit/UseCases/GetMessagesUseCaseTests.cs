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

        // A conversa agrega as mensagens; não existe um repositório separado para esta leitura.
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

    [Fact]
    public async Task ExecuteAsync_WithNoMessages_ShouldReturnCachedValueWithoutQueryingRepository()
    {
        // Arrange
        var conversationId = Guid.NewGuid();
        var cachedResponse = new List<MessageResponse>
        {
            new MessageResponse
            (
                Guid.NewGuid(),
                "user",
                "Cached message",
                null,
                DateTime.UtcNow
            )
        };

        var mockRepo = new Mock<IConversationRepository>();
        var mockCache = new Mock<ICacheService>();

        // Setup do Cache para retornar o valor em cache
        mockCache.Setup(cache => cache.GetAsync<IReadOnlyList<MessageResponse>>(
            CacheKeys.ConversationsMessages(conversationId),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync(cachedResponse);

        var mockUseCase = new GetMessagesUseCase(mockRepo.Object, mockCache.Object);

        // Act
        var result = await mockUseCase.ExecuteAsync(conversationId, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Same(cachedResponse, result.Value);

        // Assert -> comportamento crítico: nem sequer verifica se a conversa existe
        mockRepo.Verify(repo => repo.GetByIdWithMessagesAsync(
            It.IsAny<Guid>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_WithValidCacheMiss_ShouldPopulateCacheWithCorrectTtl()
    {
        // Arrange
        var conversationId = Guid.NewGuid();
        var conversation = new Conversation
        {
            Id = conversationId,
            UserId = Guid.NewGuid(),
            Title = "Conversation",
            Messages = new List<Message>
            {
                new Message
                {
                    Id = Guid.NewGuid(),
                    ConversationId = conversationId,
                    Role = "user",
                    Content = "Hi",
                    ImageUrl = null,
                    CreatedAt = DateTime.UtcNow
                }
            },
        };

        var mockRepo = new Mock<IConversationRepository>();
        var mockCache = new Mock<ICacheService>();

        // Setup do Cache para simular cache vazio
        mockCache.Setup(cache => cache.GetAsync<IReadOnlyList<MessageResponse>>(
            CacheKeys.ConversationsMessages(conversationId),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<MessageResponse>?)null);

        mockRepo.Setup(repo => repo.GetByIdWithMessagesAsync(
            conversationId,
            It.IsAny<CancellationToken>()))
            .ReturnsAsync(conversation);

        var mockUseCase = new GetMessagesUseCase(mockRepo.Object, mockCache.Object);

        // Act
        await mockUseCase.ExecuteAsync(conversationId, CancellationToken.None);

        // Assert
        mockCache.Verify(cache => cache.SetAsync(
            CacheKeys.ConversationsMessages(conversationId),
            It.IsAny<IReadOnlyList<MessageResponse>>(),
            CacheKeys.ConversationsMessagesTTL,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_WithNonExistentConversation_ShouldNotPopulateCache()
    {
        // Arrange
        var conversationId = Guid.NewGuid();

        var mockRepo = new Mock<IConversationRepository>();
        var mockCache = new Mock<ICacheService>();

        // Setup do Cache para simular cache vazio
        mockCache.Setup(cache => cache.GetAsync<IReadOnlyList<MessageResponse>>(
            CacheKeys.ConversationsMessages(conversationId),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<MessageResponse>?)null);

        // Setup do GetByIdWithMessagesAsync para retornar null, simulando que a conversa não existe
        mockRepo.Setup(repo => repo.GetByIdWithMessagesAsync(
            conversationId,
            It.IsAny<CancellationToken>()))
            .ReturnsAsync((Conversation?)null);

        var mockUseCase = new GetMessagesUseCase(mockRepo.Object, mockCache.Object);

        // Act
        await mockUseCase.ExecuteAsync(conversationId, CancellationToken.None);

        // Assert -> comportamento crítico: a cache não deve ser populada
        mockCache.Verify(cache => cache.SetAsync(
            It.IsAny<string>(),
            It.IsAny<IReadOnlyList<MessageResponse>>(),
            It.IsAny<TimeSpan>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_WithEqualCreateAt_ShouldOrderByIdAndCacheTheSameOrder()
    {
        // Arrange -> o empate em CreatedAt obriga o use case a usar o Id como desempate.
        var conversationId = Guid.NewGuid();
        var createdAt = DateTime.UtcNow;
        var firstId = Guid.Parse("00000000-0000-0000-0000-000000000001");
        var secondId = Guid.Parse("00000000-0000-0000-0000-000000000002");
        var conversation = new Conversation
        {
            Id = conversationId,
            UserId = Guid.NewGuid(),
            Title = "Conversation",
            Messages =
            [
                new Message
                {
                    Id = secondId,
                    ConversationId = conversationId,
                    Role = "assistant",
                    Content = "Second",
                    ImageUrl = null,
                    CreatedAt = createdAt
                },
                new Message
                {
                    Id = firstId,
                    ConversationId = conversationId,
                    Role = "user",
                    Content = "First",
                    ImageUrl = null,
                    CreatedAt = createdAt
                }
            ]
        };

        var mockRepo = new Mock<IConversationRepository>();
        var mockCache = new Mock<ICacheService>();
        List<MessageResponse>? cachedMessages = null;

        // Setup do Cache para simular cache vazio
        mockCache.Setup(cache => cache.GetAsync<IReadOnlyList<MessageResponse>>(
            CacheKeys.ConversationsMessages(conversationId),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<MessageResponse>?)null);

        mockCache.Setup(cache => cache.SetAsync(
            CacheKeys.ConversationsMessages(conversationId),
            It.IsAny<List<MessageResponse>>(),
            CacheKeys.ConversationsMessagesTTL,
            It.IsAny<CancellationToken>()))
            .Callback<string, List<MessageResponse>, TimeSpan, CancellationToken>(
                (_, value, _, _) => cachedMessages = value);

        mockRepo.Setup(repo => repo.GetByIdWithMessagesAsync(
            conversationId,
            It.IsAny<CancellationToken>()))
            .ReturnsAsync(conversation);

        var mockUseCase = new GetMessagesUseCase(mockRepo.Object, mockCache.Object);

        // Act
        var result = await mockUseCase.ExecuteAsync(conversationId, CancellationToken.None);

        // Assert
        Assert.NotNull(result.Value);
        Assert.Equal(new[] { firstId, secondId }, result.Value.Select(m => m.Id));
        Assert.NotNull(cachedMessages);
        Assert.Equal(new[] { firstId, secondId }, cachedMessages.Select(m => m.Id));
    }
}
