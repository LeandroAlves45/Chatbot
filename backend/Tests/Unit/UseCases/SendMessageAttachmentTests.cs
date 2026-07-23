using System.Runtime.CompilerServices;
using Application.Abstractions;
using Application.Common;
using Application.DTOs;
using Application.UseCases;
using Domain.Entities;
using Domain.Interfaces;
using Microsoft.Extensions.Logging;
using Moq;

namespace Tests.Unit.UseCases;

/// <summary>
/// Cobre ownership, mensagem apenas com imagem e terminação segura do stream.
/// </summary>
public sealed class SendMessageAttachmentTests
{
    private readonly Mock<IConversationRepository> _conversations = new();
    private readonly Mock<IAnthropicService> _anthropic = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<ICacheService> _cache = new();
    private readonly Mock<IAttachmentRepository> _attachments = new();
    private readonly Mock<ILogger<SendMessageUseCase>> _logger = new();

    private SendMessageUseCase CreateSubject() => new(
        _conversations.Object,
        _anthropic.Object,
        _unitOfWork.Object,
        _cache.Object,
        _attachments.Object,
        _logger.Object
    );

    [Fact]
    public async Task PrepareAsync_WhenAttachmentIsUnavailable_ReturnsUniformNotFound()
    {
        // Arrange
        var conversation = CreateConversation();
        var attachmentId = Guid.NewGuid();
        SetupConversation(conversation);
        _attachments
            .Setup(repo => repo.GetAvailableAsync(
                attachmentId,
                conversation.Id,
                default
            ))
            .ReturnsAsync((Attachment?)null);

        // Act
        var result = await CreateSubject().PrepareAsync(
            conversation.Id,
            new SendMessageRequest("Question", attachmentId)
        );

        // Assert
        Assert.Equal("attachment_not_found", result.Error?.Code);
    }

    [Fact]
    public async Task PrepareAsync_WithAvailableAttachment_PersistsImageOnlyMessage()
    {
        // Arrange
        var conversation = CreateConversation();
        var attachment = CreateAttachment(conversation.Id);
        SetupConversation(conversation);
        _attachments
            .Setup(repo => repo.GetAvailableAsync(
                attachment.Id,
                conversation.Id,
                default
            ))
            .ReturnsAsync(attachment);

        // Act
        var result = await CreateSubject().PrepareAsync(
            conversation.Id,
            new SendMessageRequest(string.Empty, attachment.Id)
        );

        // Assert
        Assert.Equal(
            (true, string.Empty, attachment.Id, attachment),
            (
                result.IsSuccess,
                result.Value?.UserMessageEntity.Content,
                result.Value?.UserMessageEntity.AttachmentId,
                result.Value?.UserMessageEntity.Attachment
            )
        );
    }

    [Fact]
    public async Task StreamAssistantReplyAsync_WhenProviderReturnsNoText_EmitsTypedError()
    {
        // Arrange
        var preparation = await PrepareTextMessageAsync();
        _anthropic
            .Setup(service => service.StreamClaudeAsync(
                It.IsAny<IReadOnlyList<Message>>(),
                It.IsAny<CancellationToken>()
            ))
            .Returns(EmptyStream());

        var events = await CollectAsync(
            CreateSubject().StreamAssistantReplyAsync(preparation)
        );

        // Assert
        Assert.Equal(
            (StreamEventKind.Error, "empty_assistant_response"),
            (events.Single().Kind, events.Single().Error?.Code)
        );
    }

    [Fact]
    public async Task StreamAssistantReplyAsync_WhenProviderReturnsNoText_DoesNotPersistAssistant()
    {
        // Arrange
        var preparation = await PrepareTextMessageAsync();
        _unitOfWork.Invocations.Clear();
        _anthropic
            .Setup(service => service.StreamClaudeAsync(
                It.IsAny<IReadOnlyList<Message>>(),
                It.IsAny<CancellationToken>()
            ))
            .Returns(EmptyStream());

        // Act
        await CollectAsync(CreateSubject().StreamAssistantReplyAsync(preparation));

        // Assert
        _unitOfWork.Verify(
            uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Fact]
    public async Task StreamAssistantReplyAsync_WhenClientCancels_PropagatesCancellation()
    {
        // Arrange
        var preparation = await PrepareTextMessageAsync();
        using var cts = new CancellationTokenSource();
        _anthropic
            .Setup(service => service.StreamClaudeAsync(
                It.IsAny<IReadOnlyList<Message>>(),
                It.IsAny<CancellationToken>()
            ))
            .Returns(CancelledStream(cts.Token));
        await cts.CancelAsync();

        // Act & Assert
        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            CollectAsync(CreateSubject().StreamAssistantReplyAsync(preparation, cts.Token))
        );
    }

    [Fact]
    public async Task StreamAssistantReplyAsync_WhenProviderFails_LogsIdWithoutPrompt()
    {
        // Arrange
        var preparation = await PrepareTextMessageAsync();
        _anthropic
            .Setup(service => service.StreamClaudeAsync(
                It.IsAny<IReadOnlyList<Message>>(),
                It.IsAny<CancellationToken>()
            ))
            .Returns(FailingStream());

        // Act
        await CollectAsync(CreateSubject().StreamAssistantReplyAsync(preparation));

        // Assert
        _logger.Verify(
            logger => logger.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) =>
                    state.ToString()!.Contains(
                        preparation.Conversation.Id.ToString(),
                        StringComparison.Ordinal
                    )
                    && !state.ToString()!.Contains("Question", StringComparison.Ordinal)
                ),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()
            ),
            Times.Once
        );
    }

    private async Task<SendMessageUseCase.StreamPreparation> PrepareTextMessageAsync()
    {
        var conversation = CreateConversation();
        SetupConversation(conversation);
        var result = await CreateSubject().PrepareAsync(
            conversation.Id,
            new SendMessageRequest("Question", null)
        );
        return result.Value!;
    }

    private void SetupConversation(Conversation conversation)
    {
        _conversations
            .Setup(repo => repo.GetByIdWithMessagesAsync(
                conversation.Id,
                It.IsAny<CancellationToken>()
            ))
            .ReturnsAsync(conversation);
        _unitOfWork
            .Setup(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        _cache
            .Setup(cache => cache.RemoveAsync(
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
        CreatedAt = DateTime.UtcNow.AddMinutes(-1),
        UpdatedAt = DateTime.UtcNow,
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

    private static async IAsyncEnumerable<string> EmptyStream()
    {
        await Task.Yield();
        yield break;
    }

    private static async IAsyncEnumerable<string> CancelledStream(
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await Task.Yield();
        cancellationToken.ThrowIfCancellationRequested();
        yield break;
    }

    private static async IAsyncEnumerable<string> FailingStream()
    {
        await Task.Yield();
        throw new HttpRequestException("remote failure");
#pragma warning disable CS0162 // Unreachable code detected
        yield break;
#pragma warning restore CS0162 // Unreachable code detected
    }

    private static async Task<List<StreamEvent<SendMessageResponse>>> CollectAsync(
        IAsyncEnumerable<StreamEvent<SendMessageResponse>> source)
    {
        var events = new List<StreamEvent<SendMessageResponse>>();
        await foreach (var item in source)
        {
            events.Add(item);
        }
        return events;
    }
}
