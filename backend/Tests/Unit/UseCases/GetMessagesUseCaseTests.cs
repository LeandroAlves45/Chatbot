using Xunit;
using Moq;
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
        // Arrange -> Cria um mock do IConversationRepository e do IMessageRepository
        var mockRepo = new Mock<IConversationRepository>();
        var mockMessageRepo = new Mock<IMessageRepository>();

        // Mock do UseCase
        var mockUseCase = new GetMessagesUseCase(mockRepo.Object, mockMessageRepo.Object);

        // Setup do GetByIdAsync para retornar null
        mockRepo.Setup(repo => repo.GetByIdAsync(
            It.IsAny<Guid>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync((Conversation?)null);

        // Act
        var result = await mockUseCase.ExecuteAsync(
            Guid.NewGuid(),
            CancellationToken.None
        );

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains("Conversation not found", result.ErrorMessage);
    }

    [Fact]
    public async Task ExecuteAsync_WithExistingConversation_ReturnsMessageFromRepository()
    {
        // Arrange -> Cria uma conversa com 3 mensagens
        var conversation = new Conversation
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Title = "Conversation 1",
            Messages = new List<Message>
            {
                new Message
                {
                    Id = Guid.NewGuid(),
                    ConversationId = Guid.NewGuid(),
                    Role = "user",
                    Content = "Hello",
                    ImageUrl = null,
                    CreatedAt = DateTime.UtcNow
                },
                new Message
                {
                    Id = Guid.NewGuid(),
                    ConversationId = Guid.NewGuid(),
                    Role = "assistant",
                    Content = "Hi, how are you?",
                    ImageUrl = null,
                    CreatedAt = DateTime.UtcNow
                },
                new Message
                {
                    Id = Guid.NewGuid(),
                    ConversationId = Guid.NewGuid(),
                    Role = "user",
                    Content = "Hi",
                    ImageUrl = null,
                    CreatedAt = DateTime.UtcNow
                }
            },
        };

        // Mock do IMessageRepository e de IConversationRepository
        var mockRepo = new Mock<IConversationRepository>();
        var mockMessageRepo = new Mock<IMessageRepository>();

        // Setup do GetByIdAsync para retornar a conversa
        mockRepo.Setup(repo => repo.GetByIdAsync(
            conversation.Id,
            It.IsAny<CancellationToken>()))
            .ReturnsAsync(conversation);

        // Setup do GetByConversationIdAsync para retornar as mensagens da conversa
        // (sem isto, o mock devolve null por omissão e o Select() no use case rebenta)
        mockMessageRepo.Setup(repo => repo.GetByConversationIdAsync(
            conversation.Id,
            It.IsAny<CancellationToken>()))
            .ReturnsAsync(conversation.Messages.ToList());

        // Mock do UseCase
        var mockUseCase = new GetMessagesUseCase(mockRepo.Object, mockMessageRepo.Object);

        // Act
        var result = await mockUseCase.ExecuteAsync(
            conversation.Id,
            CancellationToken.None
        );

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value); // Informa o compilador e o teste que o Value não é nulo daqui para a frente
        Assert.Equal(3, result.Value.Count);
        // Convertemos para List ou usamos o ElementAt para inspecionar o índice 0 de forma segura
        var firstMessage = result.Value.First();
        // Verifica se as mensagens foram retornadas na ordem correta
        Assert.Equal(conversation.Messages.First().Content, firstMessage.Content);
    }
}