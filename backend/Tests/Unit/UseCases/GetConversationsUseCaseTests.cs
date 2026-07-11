using Xunit;
using Moq;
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

        // Mock do IConversationRepository
        var mockRepo = new Mock<IConversationRepository>();

        // Setup do GetAllByUserIdAsync
        mockRepo.Setup(repo => repo.GetAllByUserIdAsync(
            It.IsAny<Guid>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync(conversations);

        // Mock do UseCase
        var mockUseCase = new GetConversationsUseCase(mockRepo.Object);

        // Act
        var result = await mockUseCase.ExecuteAsync(CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value); // Informa o compilador e o teste que o Value não é nulo daqui para a frente
        Assert.Equal(2, result.Value.Count);
        // Verifica se as conversas foram retornadas na ordem correta
        Assert.Equal(conversations[0].Title, result.Value[0].Title);
        Assert.Equal(conversations[1].Title, result.Value[1].Title);
    }

    [Fact]
    public async Task ExecuteAsync_WithNoConversations_ReturnsEmptySuccessResult()
    {
        // Arrange
        var conversations = new List<Conversation>();

        var mockRepo = new Mock<IConversationRepository>();

        mockRepo.Setup(repo => repo.GetAllByUserIdAsync(
            It.IsAny<Guid>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync(conversations);

        var mockUseCase = new GetConversationsUseCase(mockRepo.Object);

        // Act
        var result = await mockUseCase.ExecuteAsync(CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value); // Informa o compilador e o teste que o Value não é nulo daqui para a frente
        Assert.Empty(result.Value);
    }
}