using Application.UseCases;
using Domain.Entities;
using Domain.Interfaces;

using Moq;
using Xunit;

namespace Tests.Unit.UseCases;

/// <summary>
/// Verifica a orquestração do caso de uso de apagar uma conversa.
/// </summary>
public class DeleteConversationUseCaseTests
{
    private readonly Mock<IConversationRepository> mockRepo = new();
    private readonly Mock<IUnitOfWork> mockUnitOfWork = new();

    /// <summary>
    /// Cria o use case real com as fronteiras externas substituídas por mocks.
    /// </summary>
    private DeleteConversationUseCase CreateUseCase()
    {
        return new DeleteConversationUseCase(
            mockRepo.Object,
            mockUnitOfWork.Object
        );
    }

    /// <summary>
    /// Cria uma conversa válida para os cenários de delete.
    /// </summary>
    private static Conversation CreateConversation()
    {
        return new Conversation
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Title = "Conversation to Delete",
            Messages = [],
            CreatedAt = DateTime.UtcNow.AddDays(-2),
            UpdatedAt = DateTime.UtcNow.AddDays(-1)
        };
    }

    [Fact]
    public async Task ExecuteAsync_WithExistingConversation_DeletesAndReturnsSuccess()
    {
        // Arrange
        var conversation = CreateConversation();
        var cancellationToken = new CancellationToken();
        var deletedConversation = (Conversation?)null;

        mockRepo
            .Setup(repo => repo.GetByIdAsync(conversation.Id, cancellationToken))
            .ReturnsAsync(conversation);

        mockRepo
            .Setup(repo => repo.DeleteAsync(conversation, cancellationToken))
            .Callback<Conversation, CancellationToken>(
                (value, _) => deletedConversation = value
            )
            .Returns(Task.CompletedTask);

        mockUnitOfWork
            .Setup(unitOfWork => unitOfWork.SaveChangesAsync(cancellationToken))
            .ReturnsAsync(1);

        var useCase = CreateUseCase();

        // Act
        var result = await useCase.ExecuteAsync(
            conversation.Id,
            cancellationToken
        );

        // Assert
        Assert.Equal(
            (true, conversation),
            (result.IsSuccess, deletedConversation)
        );
    }

    [Fact]
    public async Task ExecuteAsync_WithNonExistingConversation_ReturnsFailure()
    {
        // Arrange
        var conversationId = Guid.NewGuid();
        var cancellationToken = new CancellationToken();

        mockRepo
            .Setup(repo => repo.GetByIdAsync(conversationId, cancellationToken))
            .ReturnsAsync((Conversation?)null);

        var useCase = CreateUseCase();

        // Act
        var result = await useCase.ExecuteAsync(conversationId, cancellationToken);

        // Assert
        Assert.Equal(
            (false, "Conversation not found"),
            (result.IsSuccess, result.ErrorMessage)
        );
    }

    [Fact]
    public async Task ExecuteAsync_WithExistingConversation_CallsUnitOfWorkSaveChangesAsync()
    {
        // Arrange
        var conversation = CreateConversation();
        var cancellationToken = new CancellationToken();

        mockRepo
            .Setup(repo => repo.GetByIdAsync(conversation.Id, cancellationToken))
            .ReturnsAsync(conversation);

        mockRepo
            .Setup(repo => repo.DeleteAsync(conversation, cancellationToken))
            .Returns(Task.CompletedTask);

        var useCase = CreateUseCase();

        // Act
        await useCase.ExecuteAsync(conversation.Id, cancellationToken);

        // Assert
        mockUnitOfWork.Verify(
            unitOfWork => unitOfWork.SaveChangesAsync(cancellationToken),
            Times.Once()
        );
    }
}
