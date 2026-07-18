using Application.Common;
using Application.Abstractions;
using Application.UseCases;
using Application.DTOs;
using Domain.Interfaces;
using Domain.Entities;

using Xunit;
using Moq;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;

namespace Tests.Unit.UseCases;

public class SendMessageUseCaseTests
{
    // Preparação: mocks das dependências
    private readonly Mock<IConversationRepository> mockRepo = new();
    private readonly Mock<IUnitOfWork> mockUnitOfWork = new();
    private readonly Mock<IAnthropicService> mockAnthropic = new();
    private readonly Mock<ICacheService> mockCache = new();

    // ─────────────────────────────────────────────
    // Helpers
    // ─────────────────────────────────────────────

    private static Conversation CreateConversation() => new()
    {
        Id = Guid.NewGuid(),
        UserId = Guid.NewGuid(),
        Title = "Test Conversation",
        Messages = [],
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };

    private SendMessageUseCase CreateUseCase() => new(
        mockRepo.Object,
        mockAnthropic.Object,
        mockUnitOfWork.Object,
        mockCache.Object
    );

    private async Task<SendMessageUseCase.StreamPreparation> PrepareValidAsync(
        SendMessageUseCase useCase,
        Conversation conversation)
    {
        mockRepo
            .Setup(repo => repo.GetByIdWithMessagesAsync(conversation.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(conversation);

        mockUnitOfWork
            .Setup(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var result = await useCase.PrepareAsync(
            conversation.Id,
            new SendMessageRequest("Hello, world!", null),
            CancellationToken.None);

        return result.Value!;
    }

    private static async IAsyncEnumerable<string> FakeStream(
        IReadOnlyList<string> chunks,
        int? failAtIndex = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default
    )
    {
        for (var index = 0; index <= chunks.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (failAtIndex == index)
            {
                throw new InvalidOperationException("Anthropic SDK secret");
            }

            if (index == chunks.Count)
                yield break;

            await Task.Yield();
            yield return chunks[index];
        }
    }

    private static async Task<IReadOnlyList<T>> CollectAsync<T>(IAsyncEnumerable<T> source)
    {
        var items = new List<T>();
        await foreach (var item in source)
        {
            items.Add(item);
        }
        return items;
    }


    // ─────────────────────────────────────────────
    // PrepareAsync
    // ─────────────────────────────────────────────
    [Fact]
    public async Task PrepareAsync_WithNonExistingConversation_ShouldReturnFailure()
    {
        // Arrange
        var conversationId = Guid.NewGuid();
        mockRepo
            .Setup(repo => repo.GetByIdWithMessagesAsync(conversationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Conversation?)null);

        var useCase = CreateUseCase();

        // Act
        var result = await useCase.PrepareAsync(
            conversationId,
            new SendMessageRequest("Hello, world!", null),
            CancellationToken.None
        );

        // Assert -> resultado observável, sem testar detalhes
        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task PrepareAsync_MustPersistUserMessage_ToTheRecordedConversation()
    {
        // Arrange
        var conversation = CreateConversation();
        var useCase = CreateUseCase();

        // Act
        await PrepareValidAsync(useCase, conversation);

        // Assert -> Verifica o estado da entidade, não apenas uma chamada ao mock
        Assert.Collection(
            conversation.Messages,
            message =>
            {
                Assert.Equal("user", message.Role);
                Assert.Equal("Hello, world!", message.Content);
            }
        );
    }

    [Fact]
    public async Task PrepareAsync_MustPersistUserMessage_BeforeReturning()
    {
        // Arrange
        var conversation = CreateConversation();
        var useCase = CreateUseCase();

        // Act
        await PrepareValidAsync(useCase, conversation);

        // Assert -> neste teste a gravação antecipada é o comportamento esperado
        mockUnitOfWork.Verify(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task PrepareAsync_MustInvalidateCache_AfterPersistingUserMessage()
    {
        // Arrange
        var conversation = CreateConversation();
        var useCase = CreateUseCase();

        // Act
        await PrepareValidAsync(useCase, conversation);

        // Assert -> neste teste a invalidação do cache é o comportamento esperado
        mockCache.Verify(
            cache => cache.RemoveAsync(CacheKeys.ConversationsMessages(conversation.Id), It.IsAny<CancellationToken>()),
            Times.Once
        );
        mockCache.Verify(
            cache => cache.RemoveAsync(CacheKeys.ConversationsList, It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    // ─────────────────────────────────────────────
    // StreamAssistantReplyAsync — caminho feliz
    // ─────────────────────────────────────────────
    [Fact]
    public async Task StreamAssistantReplyAsync_HappyPath_ShouldEmitChunksAndFinishWithDone()
    {
        // Arrange
        var conversation = CreateConversation();
        var useCase = CreateUseCase();
        var preparation = await PrepareValidAsync(useCase, conversation);

        mockAnthropic
            .Setup(anthropic => anthropic.StreamClaudeAsync(
                It.IsAny<IReadOnlyList<Message>>(),
                It.IsAny<CancellationToken>()
            ))
            .Returns(FakeStream(["Hello", " ", "world!"]));

        // Act
        var events = await CollectAsync(useCase.StreamAssistantReplyAsync(preparation));

        // Assert
        Assert.Collection(
            events,
            streamEvent =>
            {
                Assert.Equal(StreamEventKind.Chunk, streamEvent.Kind);
                Assert.Equal("Hello", streamEvent.ChunkText);
            },
            streamEvent =>
            {
                Assert.Equal(StreamEventKind.Chunk, streamEvent.Kind);
                Assert.Equal(" ", streamEvent.ChunkText);
            },
            streamEvent =>
            {
                Assert.Equal(StreamEventKind.Chunk, streamEvent.Kind);
                Assert.Equal("world!", streamEvent.ChunkText);
            },
            streamEvent =>
            {
                Assert.Equal(StreamEventKind.Done, streamEvent.Kind);
                Assert.Equal(
                    "Hello world!",
                    streamEvent.DonePayload!.AssistantMessage.Content);
            });
    }

    [Fact]
    public async Task StreamAssistantReplyAsync_HappyPath_MustPersistAssistantMessage()
    {
        // Arrange
        var conversation = CreateConversation();
        var useCase = CreateUseCase();
        var preparation = await PrepareValidAsync(useCase, conversation);

        mockAnthropic
            .Setup(anthropic => anthropic.StreamClaudeAsync(
                It.IsAny<IReadOnlyList<Message>>(),
                It.IsAny<CancellationToken>()
            ))
            .Returns(FakeStream(["Claude Message"]));

        // Ignora a primeira gravação, que pertence a PrepareAsync
        mockUnitOfWork.Invocations.Clear();

        // Act -> consumir até ao fim é obrigatório, async iterators são lazy
        await CollectAsync(useCase.StreamAssistantReplyAsync(preparation));

        // Assert
        mockUnitOfWork.Verify(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task StreamAssistantReplyAsync_HappyPath_MustInvalidateCacheAgainAfterAssistantMessage()
    {
        // Arrange
        var conversation = CreateConversation();
        var useCase = CreateUseCase();
        var preparation = await PrepareValidAsync(useCase, conversation);

        mockAnthropic
            .Setup(anthropic => anthropic.StreamClaudeAsync(
                It.IsAny<IReadOnlyList<Message>>(),
                It.IsAny<CancellationToken>()
            ))
            .Returns(FakeStream(["Claude Message"]));

        // Ignora a primeira gravação, que pertence a PrepareAsync
        mockCache.Invocations.Clear();

        // Act -> consumir até ao fim é obrigatório, async iterators são lazy
        await CollectAsync(useCase.StreamAssistantReplyAsync(preparation));

        // Assert -> neste teste a invalidação do cache é o comportamento esperado
        mockCache.Verify(
            cache => cache.RemoveAsync(CacheKeys.ConversationsMessages(conversation.Id), It.IsAny<CancellationToken>()),
            Times.Once
        );
        mockCache.Verify(
            cache => cache.RemoveAsync(CacheKeys.ConversationsList, It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    // ─────────────────────────────────────────────
    // StreamAssistantReplyAsync — falha a meio
    // ─────────────────────────────────────────────
    [Fact]
    public async Task StreamAssistantReplyAsync_WithFailure_ShouldEmitErrorIfFinishedInTheMiddle()
    {
        // Arrange
        var conversation = CreateConversation();
        var useCase = CreateUseCase();
        var preparation = await PrepareValidAsync(useCase, conversation);

        mockAnthropic
            .Setup(anthropic => anthropic.StreamClaudeAsync(
                It.IsAny<IReadOnlyList<Message>>(),
                It.IsAny<CancellationToken>()
            ))
            .Returns(FakeStream(["First", "Second"], failAtIndex: 2));

        // Act
        var events = await CollectAsync(useCase.StreamAssistantReplyAsync(preparation));

        // Assert -> os detalhes "Anthropic SDK secret" nunca atravessam a boundary
        Assert.Collection(
            events,
            streamEvent => Assert.Equal("First", streamEvent.ChunkText),
            streamEvent => Assert.Equal("Second", streamEvent.ChunkText),
            streamEvent =>
            {
                Assert.Equal(StreamEventKind.Error, streamEvent.Kind);
                Assert.Equal(
                    "Failure to communicate with Claude",
                    streamEvent.ErrorMessage);
            });
    }

    [Fact]
    public async Task StreamAssistantReplyAsync_WithFailure_ShouldNotPersistAssistantMessage()
    {
        // Arrange
        var conversation = CreateConversation();
        var useCase = CreateUseCase();
        var preparation = await PrepareValidAsync(useCase, conversation);

        mockAnthropic
            .Setup(anthropic => anthropic.StreamClaudeAsync(
                It.IsAny<IReadOnlyList<Message>>(),
                It.IsAny<CancellationToken>()
            ))
            .Returns(FakeStream(["Partial"], failAtIndex: 1));

        // Ignora a primeira gravação, que pertence a PrepareAsync
        mockUnitOfWork.Invocations.Clear();

        // Act
        await CollectAsync(useCase.StreamAssistantReplyAsync(preparation));

        // Assert -> nenhuma segunda gravação depois da falha
        mockUnitOfWork.Verify(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task StreamAssistantReplyAsync_WithFailure_ShouldNotInvalidateCacheASecondTime()
    {
        // Arrange
        var conversation = CreateConversation();
        var useCase = CreateUseCase();
        var preparation = await PrepareValidAsync(useCase, conversation);

        mockAnthropic
            .Setup(anthropic => anthropic.StreamClaudeAsync(
                It.IsAny<IReadOnlyList<Message>>(),
                It.IsAny<CancellationToken>()
            ))
            .Returns(FakeStream(["Partial"], failAtIndex: 1));

        // Ignora a primeira gravação, que pertence a PrepareAsync
        mockCache.Invocations.Clear();

        // Act
        await CollectAsync(useCase.StreamAssistantReplyAsync(preparation));

        // Assert -> nenhuma segunda invalidação depois da falha
        mockCache.Verify(
            cache => cache.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Fact]
    public async Task StreamAssistantReplyAsync_MustSendMessagesToAnthropicOrderedByCreatedAtThenId()
    {
        // Arrange -> as duas mensagens têm a mesma data e são inseridas por Id
        // descendente, obrigando o ThenBy(message.Id) a desempatar.
        var conversation = CreateConversation();
        var firstId = Guid.Parse("00000000-0000-0000-0000-000000000001");
        var secondId = Guid.Parse("00000000-0000-0000-0000-000000000002");
        var createdAt = DateTime.UtcNow.AddMinutes(-2);

        conversation.Messages.Add(new Message
        {
            Id = secondId,
            ConversationId = conversation.Id,
            Role = "assistant",
            Content = "Second",
            ImageUrl = null,
            CreatedAt = createdAt
        });
        conversation.Messages.Add(new Message
        {
            Id = firstId,
            ConversationId = conversation.Id,
            Role = "user",
            Content = "First",
            ImageUrl = null,
            CreatedAt = createdAt
        });

        var useCase = CreateUseCase();
        var preparation = await PrepareValidAsync(useCase, conversation);

        // Act
        IReadOnlyList<Message>? capturedHistory = null;
        mockAnthropic
            .Setup(anthropic => anthropic.StreamClaudeAsync(
                It.IsAny<IReadOnlyList<Message>>(),
                It.IsAny<CancellationToken>()
            ))
            .Callback<IReadOnlyList<Message>, CancellationToken>((history, _) =>
            {
                capturedHistory = history;
            })
            .Returns(FakeStream(["Ok"]));

        await CollectAsync(useCase.StreamAssistantReplyAsync(preparation));

        // Assert -> filtra a mensagem adicionada pelo PrepareAsync e valida apenas
        // o par empatado que prova o desempate por Id.
        Assert.NotNull(capturedHistory);
        var controlledIds = capturedHistory!
            .Where(m => m.Id == firstId || m.Id == secondId)
            .Select(m => m.Id);

        Assert.Equal(new[] { firstId, secondId }, controlledIds);
    }

    [Fact]
    public async Task PrepareAsync_WhenSaveFails_ShouldNotInvalidateCache()
    {
        // Arrange
        var conversation = CreateConversation();
        mockRepo
            .Setup(repo => repo.GetByIdWithMessagesAsync(conversation.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(conversation);

        mockUnitOfWork
            .Setup(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DbUpdateException("Persistence failed"));

        var useCase = CreateUseCase();

        // Act & Assert
        await Assert.ThrowsAsync<DbUpdateException>(
            () => useCase.PrepareAsync(
                conversation.Id,
                new SendMessageRequest("Hello", null)
            )
        );

        mockCache.Verify(
            cache => cache.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }
}
