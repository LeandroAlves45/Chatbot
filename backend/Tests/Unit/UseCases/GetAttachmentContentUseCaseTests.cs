using Application.UseCases;
using Domain.Entities;
using Domain.Interfaces;
using Moq;

namespace Tests.Unit.UseCases;

/// <summary>
/// Garante que o objeto privado só é lido depois de confirmar a pertença da metadata.
/// </summary>
public sealed class GetAttachmentContentUseCaseTests
{
    private readonly Mock<IAttachmentRepository> _attachments = new();
    private readonly Mock<IImageStorageService> _storage = new();

    private GetAttachmentContentUseCase CreateSubject() => new(
        _attachments.Object,
        _storage.Object
    );

    [Fact]
    public async Task ExecuteAsync_WhenAttachmentDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        var conversationId = Guid.NewGuid();
        var attachmentId = Guid.NewGuid();
        _attachments
            .Setup(repo => repo.GetByIdAsync(attachmentId, default))
            .ReturnsAsync((Attachment?)null);

        // Act
        var result = await CreateSubject().ExecuteAsync(
            conversationId,
            attachmentId
        );

        // Assert
        Assert.Equal("attachment_not_found", result.Error?.Code);
    }

    [Fact]
    public async Task ExecuteAsync_WhenAttachmentBelongsToAnotherConversation_DoesNotReadStorage()
    {
        // Arrange
        var requestedConversationId = Guid.NewGuid();
        var attachment = CreateAttachment(Guid.NewGuid());
        _attachments
            .Setup(repo => repo.GetByIdAsync(attachment.Id, default))
            .ReturnsAsync(attachment);

        // Act
        await CreateSubject().ExecuteAsync(
            requestedConversationId,
            attachment.Id
        );

        // Assert
        _storage.Verify(
            service => service.DownloadAsync(
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()
            ),
            Times.Never
        );
    }

    [Fact]
    public async Task ExecuteAsync_WhenStorageObjectDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        var conversationId = Guid.NewGuid();
        var attachment = CreateAttachment(conversationId);
        _attachments
            .Setup(repo => repo.GetByIdAsync(attachment.Id, default))
            .ReturnsAsync(attachment);
        _storage
            .Setup(service => service.DownloadAsync(attachment.StoragePath, default))
            .ReturnsAsync((StoredImageContent?)null);

        // Act
        var result = await CreateSubject().ExecuteAsync(
            conversationId,
            attachment.Id
        );

        // Assert
        Assert.Equal("attachment_not_found", result.Error?.Code);
    }

    [Fact]
    public async Task ExecuteAsync_WhenAttachmentExists_ReturnsBytesAndPersistedContentType()
    {
        // Arrange
        var conversationId = Guid.NewGuid();
        var attachment = CreateAttachment(conversationId);
        var bytes = new byte[] { 0x89, 0x50, 0x4E, 0x47 };
        _attachments
            .Setup(repo => repo.GetByIdAsync(attachment.Id, default))
            .ReturnsAsync(attachment);
        _storage
            .Setup(service => service.DownloadAsync(attachment.StoragePath, default))
            .ReturnsAsync(new StoredImageContent(bytes, "application/octet-stream"));

        // Act
        var result = await CreateSubject().ExecuteAsync(
            conversationId,
            attachment.Id
        );

        // Assert
        Assert.Equal(
            (true, "image/png", Convert.ToHexString(bytes)),
            (
                result.IsSuccess,
                result.Value?.ContentType,
                Convert.ToHexString(result.Value?.Content ?? [])
            )
        );
    }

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
