using Application.UseCases;
using Domain.Entities;
using Domain.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Tests.Unit.UseCases;

/// <summary>
/// Garante que validação, quota, metadata e compensação formam uma única operação lógica.
/// </summary>
public sealed class UploadAttachmentUseCaseTests
{
    private readonly Mock<IConversationRepository> _conversations = new();
    private readonly Mock<IAttachmentRepository> _attachments = new();
    private readonly Mock<IImageContentValidator> _validator = new();
    private readonly Mock<IImageStorageService> _storage = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    private UploadAttachmentUseCase CreateSubject() => new(
        _conversations.Object,
        _attachments.Object,
        _validator.Object,
        _storage.Object,
        _unitOfWork.Object,
        NullLogger<UploadAttachmentUseCase>.Instance
    );

    [Fact]
    public async Task ExecuteAsync_WhenImageIsValid_PersistsPrivateAttachment()
    {
        // Arrange
        var conversationId = Guid.NewGuid();
        var bytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xD9 };
        await using var source = new MemoryStream(bytes);
        _conversations
            .Setup(repo => repo.GetByIdAsync(conversationId, default))
            .ReturnsAsync(new Conversation { Id = conversationId, Title = "Test Conversation" });
        _validator
            .Setup(service => service.ReadAndValidateAsync(
                source,
                "image/jpeg",
                bytes.Length,
                default
            ))
            .ReturnsAsync(bytes);

        // Act
        var result = await CreateSubject().ExecuteAsync(
            conversationId,
            source,
            "image/jpeg",
            bytes.Length
        );

        // Assert
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task ExecuteAsync_WhenSignatureIsInvalid_ReturnsTypedValidationError()
    {
        // Arrange
        var conversationId = Guid.NewGuid();
        await using var source = new MemoryStream([0x00]);
        _conversations
            .Setup(repo => repo.GetByIdAsync(conversationId, default))
            .ReturnsAsync(new Conversation { Id = conversationId, Title = "Test Conversation" });
        _validator
            .Setup(service => service.ReadAndValidateAsync(
                source,
                "image/png",
                1,
                default
            ))
            .ThrowsAsync(new ArgumentException("Invalid signature"));

        // Act
        var result = await CreateSubject().ExecuteAsync(
            conversationId,
            source,
            "image/png",
            1
        );

        // Assert
        Assert.Equal("invalid_attachment", result.Error?.Code);
    }

    [Fact]
    public async Task ExecuteAsync_WhenQuotaIsExceeded_DoesNotCallStorage()
    {
        // Arrange
        var conversationId = Guid.NewGuid();
        var bytes = new byte[10];
        await using var source = new MemoryStream(bytes);
        _conversations
            .Setup(repo => repo.GetByIdAsync(conversationId, default))
            .ReturnsAsync(new Conversation { Id = conversationId, Title = "Test Conversation" });
        _validator
            .Setup(service => service.ReadAndValidateAsync(
                source,
                "image/png",
                bytes.Length,
                default
            ))
            .ReturnsAsync(bytes);
        _attachments
            .Setup(repo => repo.GetTotalSizeAsync(conversationId, default))
            .ReturnsAsync(50L * 1024 * 1024); // 50 MB

        // Act
        await CreateSubject().ExecuteAsync(
            conversationId,
            source,
            "image/png",
            bytes.Length
        );

        // Assert
        _storage.Verify(
            service => service.SaveAsync(
                It.IsAny<string>(),
                It.IsAny<ReadOnlyMemory<byte>>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()
            ),
            Times.Never
        );
    }

    [Fact]
    public async Task ExecuteAsync_WhenMetadataCommitFails_DeletesStoredObject()
    {
        // Arrange
        var conversationId = Guid.NewGuid();
        var bytes = new byte[] { 0x89, 0x50, 0x4E, 0x47 }; // PNG signature
        await using var source = new MemoryStream(bytes);
        _conversations
            .Setup(repo => repo.GetByIdAsync(conversationId, default))
            .ReturnsAsync(new Conversation { Id = conversationId, Title = "Test Conversation" });
        _validator
            .Setup(service => service.ReadAndValidateAsync(
                source,
                "image/png",
                bytes.Length,
                default
            ))
            .ReturnsAsync(bytes);
        _unitOfWork
            .Setup(uow => uow.SaveChangesAsync(default))
            .ThrowsAsync(new InvalidOperationException("Database failure"));

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            CreateSubject().ExecuteAsync(
                conversationId,
                source,
                "image/png",
                bytes.Length
            )
        );

        _storage.Verify(
            service => service.DeleteAsync(
                It.IsAny<string>(path => path.StartsWith($"{conversationId:N}/")),
                It.IsAny<CancellationToken>()
            ),
            Times.Once
        );
    }
}
