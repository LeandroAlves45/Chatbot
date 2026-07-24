using Domain.Constants;
using Domain.Entities;
using Infrastructure.Database;
using Infrastructure.Repositories;
using Testcontainers.PostgreSql;
using Microsoft.EntityFrameworkCore;

namespace Tests.Integration.Persistence;

/// <summary>
/// Verifica no provider PostgreSQL real as garantias relacionais que não podem ser
/// demonstradas pelo provider InMemory, nomeadamente o cascade delete de mensagens.
/// </summary>
[Trait("Category", "Docker")]
public class ConversationPersistencePostgresTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:15")
        .Build();

    private ChatbotDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ChatbotDbContext>()
            .UseNpgsql(_container.GetConnectionString())
            .Options;

        return new ChatbotDbContext(options);
    }

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        await using var context = CreateContext();
        await context.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await _container.DisposeAsync();
    }

    [Trait("Category", "Docker")]
    [Fact]
    public async Task DeleteConversation_WithPersistedMessages_DeletesDependentMessages()
    {
        // Arrange
        var fixedDate = new DateTime(2026, 7, 19, 14, 0, 0, DateTimeKind.Utc);
        var conversationId = Guid.NewGuid();

        var conversation = new Conversation
        {
            Id = conversationId,
            UserId = DefaultUser.Id,
            Title = "Test Conversation",
            CreatedAt = fixedDate.AddHours(-1),
            UpdatedAt = fixedDate
        };

        conversation.AddMessage("user", "Message 1", null);
        conversation.AddMessage("user", "Message 2", null);

        await using (var seedContext = CreateContext())
        {
            seedContext.Conversations.Add(conversation);
            await seedContext.SaveChangesAsync();
        }

        await using (var commandContext = CreateContext())
        {
            var repository = new ConversationRepository(commandContext);

            var unitOfWork = new UnitOfWork(commandContext);

            var loadedConversation = await repository.GetByIdAsync(conversationId);
            Assert.NotNull(loadedConversation);

            await repository.DeleteAsync(loadedConversation);
            await unitOfWork.SaveChangesAsync();
        }

        await using (var verificationContext = CreateContext())
        {
            var conversationExist = await verificationContext.Conversations
                .AnyAsync(c => c.Id == conversationId);

            var messagesExist = await verificationContext.Messages
                .AnyAsync(m => m.ConversationId == conversationId);

            Assert.False(conversationExist);
            Assert.False(messagesExist);
        }
    }
}
