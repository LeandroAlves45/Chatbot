using Application.Abstractions;
using Application.Common;
using Application.UseCases;
using Domain.Entities;
using Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Tests.Unit.UseCases;

/// <summary>
/// Verifica commit relacional, invalidação e limpeza externa na ordem segura.
/// </summary>
public sealed class DeleteConversationUseCaseTests
{
    private readonly Mock<IConversationRepository> _conversations = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IImageStorageService> _storage = new();
    private readonly Mock<ICacheService> _cache = new();
    private readonly Mock<IAttachmentRepository> _attachments = new();

    private DeleteConversationUseCase CreateSubject() => new(
        _conversations.Object,
        _unitOfWork.Object,
        _storage.Object,
        _cache.Object,
        _attachments.Object,
        NullLogger<DeleteConversationUseCase>.Instance
    );

    [Fact]
    public async Task ExecuteAsync_WhenConversationDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        var conversationId = Guid.NewGuid();
        _conversations
            .Setup(repo => repo.GetByIdAsync(conversationId, default))
            .ReturnsAsync((Conversation?)null);

        // Act
        var result = await CreateSubject().ExecuteAsync(conversationId);

        // Assert
        Assert.Equal("conversation_not_found", result.Error?.Code);
    }

    [Fact]
    public async Task ExecuteAsync_WhenConversationDoesNotExist_DoesNotReadAttachments()
    {
        // Arrange
        var conversationId = Guid.NewGuid();
        _conversations
            .Setup(repo => repo.GetByIdAsync(conversationId, default))
            .ReturnsAsync((Conversation?)null);

        // Act
        await CreateSubject().ExecuteAsync(conversationId);

        // Assert
        _attachments.Verify(
            repo => repo.GetByConversationIdAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_WhenConversationExists_DeletesTrackedEntity()
    {
        // Arrange
        var conversation = CreateConversation();
        SetupSuccessfulConversation(conversation, []);

        // Act
        await CreateSubject().ExecuteAsync(conversation.Id);

        // Assert
        _conversations.Verify(
            repo => repo.DeleteAsync(conversation, default),
            Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_WhenCommitFails_DoesNotDeleteStorageObjects()
    {
        // Arrange
        var conversation = CreateConversation();
        var attachment = CreateAttachment(conversation.Id);
        _conversations
            .Setup(repo => repo.GetByIdAsync(conversation.Id, default))
            .ReturnsAsync(conversation);
        _attachments
            .Setup(repo => repo.GetByConversationIdAsync(conversation.Id, default))
            .ReturnsAsync([attachment]);
        _conversations
            .Setup(repo => repo.DeleteAsync(conversation, default))
            .Returns(Task.CompletedTask);
        _unitOfWork
            .Setup(uow => uow.SaveChangesAsync(default))
            .ThrowsAsync(new DbUpdateException("Commit failed"));

        // Act
        await Assert.ThrowsAsync<DbUpdateException>(() =>
            CreateSubject().ExecuteAsync(conversation.Id));

        // Assert
        _storage.Verify(
            service => service.DeleteAsync(
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_AfterCommit_DeletesEachStoragePathWithIndependentToken()
    {
        // Arrange
        var conversation = CreateConversation();
        var first = CreateAttachment(conversation.Id);
        var second = CreateAttachment(conversation.Id);
        SetupSuccessfulConversation(conversation, [first, second]);

        // Act
        await CreateSubject().ExecuteAsync(conversation.Id);

        // Assert
        _storage.Verify(
            service => service.DeleteAsync(
                It.Is<string>(path => path == first.StoragePath
                || path == second.StoragePath),
                CancellationToken.None),
            Times.Exactly(2));
    }

    [Fact]
    public async Task ExecuteAsync_WhenStorageCleanupFails_ReturnsCommittedSuccess()
    {
        // Arrange
        var conversation = CreateConversation();
        var attachment = CreateAttachment(conversation.Id);
        SetupSuccessfulConversation(conversation, [attachment]);
        _storage
            .Setup(service => service.DeleteAsync(
                attachment.StoragePath,
                CancellationToken.None))
            .ThrowsAsync(new HttpRequestException("Storage unavailable"));

        // Act
        var result = await CreateSubject().ExecuteAsync(conversation.Id);

        // Assert
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task ExecuteAsync_AfterCommit_InvalidatesBothCacheKeysWithIndependentToken()
    {
        // Arrange
        var conversation = CreateConversation();
        SetupSuccessfulConversation(conversation, []);

        // Act
        await CreateSubject().ExecuteAsync(conversation.Id);

        // Assert
        Assert.Collection(
            _cache.Invocations,
            invocation => Assert.Equal(
                new object?[]
                {
                    CacheKeys.ConversationsMessages(conversation.Id),
                    CancellationToken.None
                },
                invocation.Arguments
            ),
            invocation => Assert.Equal(
                new object?[]
                {
                    CacheKeys.ConversationsList(conversation.Id),
                    CancellationToken.None
                },
                invocation.Arguments
            )
        );
    }

    private void SetupSuccessfulConversation(
        Conversation conversation,
        IReadOnlyList<Attachment> attachments)
    {
        _conversations
            .Setup(repo => repo.GetByIdAsync(conversation.Id, default))
            .ReturnsAsync(conversation);
        _attachments
            .Setup(repo => repo.GetByConversationIdAsync(conversation.Id, default))
            .ReturnsAsync(attachments);
        _conversations
            .Setup(repo => repo.DeleteAsync(conversation, default))
            .Returns(Task.CompletedTask);
        _unitOfWork
            .Setup(uow => uow.SaveChangesAsync(default))
            .Returns(1);
        _cache
            .Setup(service => service.RemoveAsync(
                It.IsAny<string>(),
                CancellationToken.None
            ))
            .Returns(Task.CompletedTask);
        _storage
            .Setup(service => service.DeleteAsync(
                It.IsAny<string>(),
                CancellationToken.None
            ))
            .Returns(Task.CompletedTask);
    }

    private static Conversation CreateConversation() => new()
    {
        Id = Guid.NewGuid(),
        UserId = Guid.NewGuid(),
        Title = "Test Conversation",
        CreatedAt = DateTime.UtcNow.AddDays(-1),
        UpdatedAt = DateTime.UtcNow
    };

    private static Attachment CreateAttachment(Guid conversationId) => new()
    {
        Id = Guid.NewGuid(),
        ConversationId = conversationId,
        StoragePath = $"{conversationId:N}/{Guid.NewGuid():N}.png",
        ContentType = "image/png",
        SizeInBytes = 4,
        CreatedAt = DateTime.UtcNow
    };
}
