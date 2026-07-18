using Application.Abstractions;
using Application.Common;
using Application.UseCases;
using Domain.Entities;
using Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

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
    private readonly Mock<IImageStorageService> mockImageStorage = new();
    private readonly Mock<ICacheService> mockCache = new();

    /// <summary>
    /// Cria o use case real com as fronteiras externas substituídas por mocks.
    /// </summary>
    private DeleteConversationUseCase CreateUseCase()
    {
        return new DeleteConversationUseCase(
            mockRepo.Object,
            mockUnitOfWork.Object,
            mockImageStorage.Object,
            mockCache.Object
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

        // Sem isto, o mock devolve Task incompleta (default) e o teste bloqueia/lança
        mockImageStorage
            .Setup(storage => storage.DeleteConversationImagesAsync(
                conversation.Id,
                It.IsAny<CancellationToken>())
            )
            .Returns(Task.CompletedTask);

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

        // Limpeza de imagens e invalidação de cache, nesta ordem lógica
        mockImageStorage.Verify(
            storage => storage.DeleteConversationImagesAsync(
                conversation.Id,
                It.IsAny<CancellationToken>()),
            Times.Once
        );

        mockCache.Verify(
            cache => cache.RemoveAsync(CacheKeys.ConversationsList, It.IsAny<CancellationToken>()),
            Times.Once
        );

        mockCache.Verify(
            cache => cache.RemoveAsync(CacheKeys.ConversationsMessages(conversation.Id), It.IsAny<CancellationToken>()),
            Times.Once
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

        // Conversa inexistente não deve tocar no file system nem no cache
        mockImageStorage.Verify(
            storage => storage.DeleteConversationImagesAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never
        );
        mockCache.Verify(
            cache => cache.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never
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

        mockImageStorage
            .Setup(storage => storage.DeleteConversationImagesAsync(
                conversation.Id,
                It.IsAny<CancellationToken>())
            )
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

    [Fact]
    public async Task ExecuteAsync_WhenSaveFails_ShouldNotDeleteImagesOrInvalidateCache()
    {
        var conversation = CreateConversation();
        mockRepo
            .Setup(repo => repo.GetByIdAsync(conversation.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(conversation);

        mockRepo
            .Setup(repo => repo.DeleteAsync(conversation, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        mockUnitOfWork
            .Setup(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DbUpdateException("Persistence failed"));

        var useCase = CreateUseCase();

        await Assert.ThrowsAsync<DbUpdateException>(
            () => useCase.ExecuteAsync(conversation.Id)
        );

        mockImageStorage.Verify(
            storage => storage.DeleteConversationImagesAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never
        );
        mockCache.Verify(
            cache => cache.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }
}
