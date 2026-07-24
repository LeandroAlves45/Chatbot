using Application.Common;
using Application.DTOs;
using Application.UseCases;
using Domain.Entities;
using Domain.Interfaces;
using Moq;

namespace Tests.Unit.UseCases;

public sealed class GetMessagesUseCaseTests
{
    private readonly Mock<IConversationRepository> _repository = new();

    [Fact]
    public async Task ExecuteAsync_WhenConversationDoesNotExist_ReturnsNotFound()
    {
        var conversationId = Guid.NewGuid();
        _repository
            .Setup(repository => repository.ExistsAsync(
                conversationId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var result = await CreateSubject().ExecuteAsync(
            conversationId,
            before: null);

        Assert.Equal(ApplicationErrors.ConversationNotFound, result.Error);
    }

    [Fact]
    public async Task ExecuteAsync_WhenConversationDoesNotExist_DoesNotQueryMessages()
    {
        _repository
            .Setup(repository => repository.ExistsAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        await CreateSubject().ExecuteAsync(Guid.NewGuid(), before: null);

        _repository.Verify(
            repository => repository.GetMessagePageAsync(
                It.IsAny<Guid>(),
                It.IsAny<DateTime?>(),
                It.IsAny<Guid?>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_WithCursor_ForwardsCompositeCursorToRepository()
    {
        var conversationId = Guid.NewGuid();
        var cursor = new MessagePageCursor(
            new DateTime(2026, 7, 23, 10, 0, 0, DateTimeKind.Utc),
            Guid.NewGuid());
        SetupExistingConversation(conversationId);
        _repository
            .Setup(repository => repository.GetMessagePageAsync(
                conversationId,
                cursor.CreatedAt,
                cursor.Id,
                25,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        await CreateSubject().ExecuteAsync(
            conversationId,
            cursor,
            take: 25);

        _repository.VerifyAll();
    }

    [Fact]
    public async Task ExecuteAsync_WithMoreRowsThanRequested_ReturnsVisiblePageAndNextCursor()
    {
        var conversationId = Guid.NewGuid();
        var createdAt = new DateTime(2026, 7, 23, 10, 0, 0, DateTimeKind.Utc);
        var extraOldest = CreateMessage(conversationId, 1, createdAt);
        var firstVisible = CreateMessage(conversationId, 2, createdAt.AddMinutes(1));
        var secondVisible = CreateMessage(conversationId, 3, createdAt.AddMinutes(2));
        SetupExistingConversation(conversationId);
        _repository
            .Setup(repository => repository.GetMessagePageAsync(
                conversationId,
                null,
                null,
                2,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([extraOldest, firstVisible, secondVisible]);

        var result = await CreateSubject().ExecuteAsync(
            conversationId,
            before: null,
            take: 2);

        Assert.Equal(
            (
                $"{firstVisible.Id},{secondVisible.Id}",
                new MessagePageCursor(firstVisible.CreatedAt, firstVisible.Id)
            ),
            (
                string.Join(",", result.Value!.Items.Select(message => message.Id)),
                result.Value.NextBefore
            ));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(101, GetMessagesUseCase.MaxPageSize)]
    public async Task ExecuteAsync_WithOutOfRangePageSize_ClampsRepositoryTake(
        int requested,
        int expected)
    {
        var conversationId = Guid.NewGuid();
        SetupExistingConversation(conversationId);
        _repository
            .Setup(repository => repository.GetMessagePageAsync(
                conversationId,
                null,
                null,
                expected,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        await CreateSubject().ExecuteAsync(
            conversationId,
            before: null,
            take: requested);

        _repository.VerifyAll();
    }

    private GetMessagesUseCase CreateSubject() => new(_repository.Object);

    private void SetupExistingConversation(Guid conversationId)
    {
        _repository
            .Setup(repository => repository.ExistsAsync(
                conversationId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
    }

    private static Message CreateMessage(
        Guid conversationId,
        int idSuffix,
        DateTime createdAt) => new()
    {
        Id = Guid.Parse($"00000000-0000-0000-0000-{idSuffix:D12}"),
        ConversationId = conversationId,
        Role = "user",
        Content = $"message-{idSuffix}",
        CreatedAt = createdAt
    };
}
