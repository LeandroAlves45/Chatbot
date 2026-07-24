using Application.UseCases;
using Domain.Constants;
using Domain.Entities;
using Infrastructure.Database;
using Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace Tests.Integration.Persistence;

/// <summary>
/// Prova no PostgreSQL a paginação de mensagens.
/// </summary>
[Trait("Category", "Docker")]
public sealed class MessagePaginationPostgresTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:15")
        .Build();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        await using var context = CreateContext();
        await context.Database.MigrateAsync();
    }

    public async Task DisposeAsync() => await _container.DisposeAsync();

    private ChatbotDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ChatbotDbContext>()
            .UseNpgsql(_container.GetConnectionString())
            .Options;

        return new ChatbotDbContext(options);
    }

    [Trait("Category", "Docker")]
    [Fact]
    public async Task ExecuteAsync_WithEqualTimestamps_DoesNotSkipOrDuplicateMessages()
    {
        // Arrange
        var conversation = CreateConversation();
        var createdAt = new DateTime(2026, 7, 21, 10, 0, 0, DateTimeKind.Utc);
        var messages = Enumerable.Range(1, 4)
            .Select(index => new Message
            {
                Id = Guid.Parse($"00000000-0000-0000-0000-{index:D12}"),
                ConversationId = conversation.Id,
                Role = "user",
                Content = $"message {index}",
                CreatedAt = createdAt
            })
            .ToList();
        await using (var seed = CreateContext())
        {
            seed.Conversations.Add(conversation);
            seed.Messages.AddRange(messages);
            await seed.SaveChangesAsync();
        }

        // Act
        await using var query = CreateContext();
        var useCase = new GetMessagesUseCase(new ConversationRepository(query));
        var first = await useCase.ExecuteAsync(conversation.Id, before: null, take: 2);
        var second = await useCase.ExecuteAsync(
            conversation.Id,
            first.Value!.NextBefore,
            take: 2);

        // Assert
        Assert.Equal(
            messages.Select(message => message.Id),
            second.Value!.Items.Concat(first.Value.Items).Select(message => message.Id));
    }

    [Fact]
    public void Model_AfterPaginationChange_ContainsCompositeMessageIndex()
    {
        // Arrange
        using var context = CreateContext();
        var messageType = context.Model.FindEntityType(typeof(Message));

        // Act & Assert
        Assert.Contains(
            messageType!.GetIndexes(),
            index => index.Properties
                .Select(property => property.Name)
                .SequenceEqual(
                    [nameof(Message.ConversationId), nameof(Message.CreatedAt), nameof(Message.Id)]));
    }

    private static Conversation CreateConversation() => new()
    {
        Id = Guid.NewGuid(),
        UserId = DefaultUser.Id,
        Title = "Persistence test",
        CreatedAt = DateTime.UtcNow.AddMinutes(-1),
        UpdatedAt = DateTime.UtcNow
    };
}

