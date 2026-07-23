using Application.Abstractions;
using Application.Common;
using Application.DTOs;
using Application.UseCases;
using Domain.Entities;
using Domain.Interfaces;
using Moq;
using Xunit;
using Microsoft.EntityFrameworkCore;

namespace Tests.Unit.UseCases;

/// <summary>
/// Verifica a orquestração do caso de uso de renomeação de conversa.
/// </summary>
public class RenameConversationUseCaseTest
{
    private readonly Mock<IConversationRepository> mockRepo = new();
    private readonly Mock<IUnitOfWork> mockUnitOfWork = new();
    private readonly Mock<ICacheService> mockCache = new();

    /// <summary>
    /// Cria o use case real com as fronteiras externas substituídas por mocks.
    /// </summary>
    private RenameConversationUseCase CreateUseCase()
    {
        return new RenameConversationUseCase(
            mockRepo.Object,
            mockUnitOfWork.Object,
            mockCache.Object
        );
    }

    /// <summary>
    /// Cria uma conversa válida e independente para cada teste.
    /// </summary>
    private static Conversation CreateConversation()
    {
        return new Conversation
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Title = "Test Conversation",
            Messages = [],
            CreatedAt = DateTime.UtcNow.AddDays(-2),
            UpdatedAt = DateTime.UtcNow.AddDays(-1)
        };
    }

    [Fact]
    public async Task ExecuteAsync_WithValidTitle_RenamesAndReturnsSuccess()
    {
        // Arrange
        var conversation = CreateConversation();
        var cancellationToken = new CancellationToken();

        mockRepo
            .Setup(repo => repo.GetByIdAsync(conversation.Id, cancellationToken))
            .ReturnsAsync(conversation);

        mockUnitOfWork
            .Setup(unitOfWork => unitOfWork.SaveChangesAsync(cancellationToken))
            .ReturnsAsync(1);

        var useCase = CreateUseCase();
        var request = new RenameConversationRequest("New Title");

        // Act
        var result = await useCase.ExecuteAsync(
            conversation.Id,
            request,
            cancellationToken
        );

        // Assert
        Assert.Equal(
            (true, "New Title", "New Title"),
            (result.IsSuccess, result.Value?.Title, conversation.Title)
        );

        mockCache.Verify(
            cache => cache.RemoveAsync(CacheKeys.ConversationsList, cancellationToken),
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
        var result = await useCase.ExecuteAsync(
            conversationId,
            new RenameConversationRequest("New Title"),
            cancellationToken
        );

        // Assert
        Assert.Equal(
            (false, "Conversation not found."),
            (result.IsSuccess, result.Error?.Message)
        );

        // Conversa inexistente não deve tocar no cache
        mockCache.Verify(
            cache => cache.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Fact]
    public async Task ExecuteAsync_WithInvalidTitle_ReturnsFailureWithDomainMessage()
    {
        // Arrange
        var conversation = CreateConversation();
        var cancellationToken = new CancellationToken();

        mockRepo
            .Setup(repo => repo.GetByIdAsync(conversation.Id, cancellationToken))
            .ReturnsAsync(conversation);

        var useCase = CreateUseCase();

        // Act
        var result = await useCase.ExecuteAsync(
            conversation.Id,
            new RenameConversationRequest(string.Empty),
            cancellationToken
        );

        // Assert
        Assert.Equal(
            (false, "The conversation title is invalid"),
            (result.IsSuccess, result.Error?.Message)
        );

        // Título inválido não deve tocar no cache
        mockCache.Verify(
            cache => cache.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Fact]
    public async Task ExecuteAsync_WhenSaveFails_ShouldNotInvalidateCache()
    {
        var conversation = CreateConversation();
        mockRepo
            .Setup(repo => repo.GetByIdAsync(conversation.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(conversation);

        mockUnitOfWork
            .Setup(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DbUpdateException("Persistence failed"));

        var useCase = CreateUseCase();

        await Assert.ThrowsAsync<DbUpdateException>(
            () => useCase.ExecuteAsync(
                conversation.Id,
                new RenameConversationRequest("New Title"), CancellationToken.None)
        );

        mockCache.Verify(
            cache => cache.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }
}
