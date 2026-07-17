using Xunit;
using Moq;
using Application.Abstractions;
using Application.Common;
using Application.UseCases;
using Application.DTOs;
using Domain.Interfaces;
using Domain.Entities;

namespace Tests.Unit.UseCases;

public class GetConversationsUseCaseTests
{
    [Fact]
    public async Task ExecuteAsync_WithManyConversations_ShouldReturnEveryConversationByOrder()
    {
        // Arrange -> Cria 2 conversas
        var conversations = new List<Conversation>
        {
            new Conversation
            {
                Id = Guid.NewGuid(),
                UserId = Guid.NewGuid(),
                Title = "Conversation 1",
                Messages = new List<Message>(),
                UpdatedAt = DateTime.UtcNow
            },
            new Conversation
            {
                Id = Guid.NewGuid(),
                UserId = Guid.NewGuid(),
                Title = "Conversation 2",
                Messages = new List<Message>(),
                UpdatedAt = DateTime.UtcNow
            },
        };

        // Mock do IConversationRepository e de CacheService
        var mockRepo = new Mock<IConversationRepository>();
        var mockCache = new Mock<ICacheService>();

        // Setup do Cache
        mockCache.Setup(cache => cache.GetAsync<IReadOnlyList<ConversationResponse>>(
            CacheKeys.ConversationsList,
            It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<ConversationResponse>?)null); // Simula cache vazio

        // Setup do GetAllByUserIdAsync
        mockRepo.Setup(repo => repo.GetAllByUserIdAsync(
            It.IsAny<Guid>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync(conversations);

        // Mock do UseCase
        var mockUseCase = new GetConversationsUseCase(mockRepo.Object, mockCache.Object);

        // Act
        var result = await mockUseCase.ExecuteAsync(CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value); // Informa o compilador e o teste que o Value não é nulo daqui para a frente
        Assert.Equal(2, result.Value.Count);
    }

    [Fact]
    public async Task ExecuteAsync_WithNoConversations_ReturnsEmptySuccessResult()
    {
        // Arrange
        var conversations = new List<Conversation>();

        var mockRepo = new Mock<IConversationRepository>();

        var mockCache = new Mock<ICacheService>();

        // Setup do Cache
        mockCache.Setup(cache => cache.GetAsync<IReadOnlyList<ConversationResponse>>(
            CacheKeys.ConversationsList,
            It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<ConversationResponse>?)null); // Simula cache vazio

        mockRepo.Setup(repo => repo.GetAllByUserIdAsync(
            It.IsAny<Guid>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync(conversations);

        var mockUseCase = new GetConversationsUseCase(mockRepo.Object, mockCache.Object);

        // Act
        var result = await mockUseCase.ExecuteAsync(CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value); // Informa o compilador e o teste que o Value não é nulo daqui para a frente
        Assert.Empty(result.Value);

        // Uma lista vazia também é um resultado válido e deve ser cacheada,
        // evitando repetir a mesma consulta à base de dados.
        mockCache.Verify(
            cache => cache.SetAsync(
                CacheKeys.ConversationsList,
                It.Is<IReadOnlyList<ConversationResponse>>(value => value.Count == 0),
                CacheKeys.ConversationsListTTL,
                It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Fact]
    public async Task ExecuteAsync_WithCacheHit_ShouldReturnCachedValueWithoutQueryingRepository()
    {
        // Arrange
        var cachedResponse = new List<ConversationResponse>
        {
            new ConversationResponse
            {
                Id = Guid.NewGuid(),
                Title = "Cached Conversation",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            }
        };

        var mockRepo = new Mock<IConversationRepository>();
        var mockCache = new Mock<ICacheService>();

        // Setup do Cache para retornar um valor em cache
        mockCache.Setup(cache => cache.GetAsync<IReadOnlyList<ConversationResponse>>(
            CacheKeys.ConversationsList,
            It.IsAny<CancellationToken>()))
            .ReturnsAsync(cachedResponse);

        var mockUseCase = new GetConversationsUseCase(mockRepo.Object, mockCache.Object);

        // Act
        var result = await mockUseCase.ExecuteAsync(CancellationToken.None);

        // Assert -> Valor devolvido é exatamente o mesmo que estava em cache
        Assert.True(result.IsSuccess);
        Assert.Same(cachedResponse, result.Value);

        // Assert -> comportamento crítico: A BD nunca foi consultada
        mockRepo.Verify(
            repo => repo.GetAllByUserIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }
}
