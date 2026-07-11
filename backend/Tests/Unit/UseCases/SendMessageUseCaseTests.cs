using Xunit;
using Moq;
using Application.UseCases;
using Application.DTOs;
using Domain.Interfaces;
using Domain.Entities;

namespace Tests.Unit.UseCases;

public class SendMessageUseCaseTests
{
    [Fact]
    public async Task ExecuteAsync_WithNoConversation_ShouldReturnResultFailureWithMessage()
    {
        // Arrange
        var mockRepo = new Mock<IConversationRepository>();
        var mockUnitOfWork = new Mock<IUnitOfWork>();

        // Configura o método GetByIdAsync para retornar null
        mockRepo.Setup(repo => repo.GetByIdAsync(
            It.IsAny<Guid>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync((Conversation?)null);

        // Cria o mock do Repository de Anthropic
        var mockAnthropic = new Mock<IAnthropicService>();

        // Cria o UseCase real, injetando as 3 dependências do construtor
        var useCase = new SendMessageUseCase(mockRepo.Object, mockAnthropic.Object, mockUnitOfWork.Object);

        // Act
        var result = await useCase.ExecuteAsync(Guid.NewGuid(), new SendMessageRequest("Hello", null));

        // Assert
        Assert.False(result.IsSuccess);
        // Verifica que result.ErrorMessage contém "not found"
        Assert.Contains("not found", result.ErrorMessage);
        // Verifica que o mock do Repository de Anthropic nunca foi chamado com CallClaudeAsync
        mockAnthropic.Verify(anthropic => anthropic.CallClaudeAsync(
            It.IsAny<IReadOnlyList<Message>>(),
            It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_WithConversation_ShouldCallAnthropicAndPersistBothMessages()
    {
        // Arrange
        var conversation = new Conversation
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Title = "Test Conversation",
            Messages = new List<Message>(),
            UpdatedAt = DateTime.UtcNow
        };

        var mockRepo = new Mock<IConversationRepository>();

        // Mock do UnitOfWork
        var mockUnitOfWork = new Mock<IUnitOfWork>();

        // Configura o método GetByIdAsync para retornar a conversa
        mockRepo.Setup(repo => repo.GetByIdAsync(
            conversation.Id,
            It.IsAny<CancellationToken>()))
            .ReturnsAsync(conversation);

        // Cria o mock do Repository de Anthropic
        var mockAnthropic = new Mock<IAnthropicService>();

        // Configura o método CallClaudeAsync para retornar uma resposta
        mockAnthropic.Setup(anthropic => anthropic.CallClaudeAsync(
            It.IsAny<IReadOnlyList<Message>>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync("Claude Response");

        // Cria o UseCase real, injetando os mocks das 3 dependências
        var useCase = new SendMessageUseCase(
            mockRepo.Object,
            mockAnthropic.Object,
            mockUnitOfWork.Object
        );

        // Act
        var result = await useCase.ExecuteAsync(
            conversation.Id, new SendMessageRequest("Hello", null),
            CancellationToken.None
        );

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value); // Informa o compilador e o teste que o Value não é nulo daqui para a frente
        Assert.Contains("Hello", result.Value.UserMessage.Content);
        Assert.Contains("Claude Response", result.Value.AssistantMessage.Content);
        // Verifica se conversation.Messages tem contagem de 2 mensagens
        Assert.Equal(2, conversation.Messages.Count);
        // Verifica que o UnitOfWork foi chamado exatamente uma vez com SaveChangesAsync
        mockUnitOfWork.Verify(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}