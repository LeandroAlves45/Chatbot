using Domain.Constants;
using Domain.Entities;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace Tests.Integration.Persistence;

/// <summary>
/// Prova no PostgreSQL as constraints que protegem a associação de attachments.
/// </summary>
[Trait("Category", "Docker")]
public sealed class AttachmentPersistencePostgresTests : IAsyncLifetime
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

    [Trait("Category", "Docker")]
    [Fact]
    public async Task DeleteConversation_WithMessageAndAttachment_RemovesAllMetadata()
    {
        // Arrange
        var conversation = CreateConversation();
        var attachment = CreateAttachment(conversation.Id);
        var message = conversation.AddMessage("user", "Question", attachment.Id);
        message.Attachment = attachment;
        conversation.Attachments.Add(attachment);
        await using (var seed = CreateContext())
        {
            seed.Conversations.Add(conversation);
            await seed.SaveChangesAsync();
        }

        // Act
        await using (var command = CreateContext())
        {
            var persisted = await command.Conversations.FindAsync(conversation.Id);
            Assert.NotNull(persisted);
            command.Conversations.Remove(persisted);
            await command.SaveChangesAsync();
        }

        // Assert
        await using var verification = CreateContext();
        Assert.Equal(
            (false, false, false),
            (
                await verification.Conversations.AnyAsync(item => item.Id == conversation.Id),
                await verification.Messages.AnyAsync(item => item.Id == message.Id),
                await verification.Attachments.AnyAsync(item => item.Id == attachment.Id)
            )
        );
    }

    [Trait("Category", "Docker")]
    [Fact]
    public async Task SaveChanges_WithDuplicateAttachmentId_ThrowsDbUpdateException()
    {
        // Arrange
        var conversation = CreateConversation();
        var attachment = CreateAttachment(conversation.Id);
        conversation.Attachments.Add(attachment);
        await using (var seed = CreateContext())
        {
            seed.Conversations.Add(conversation);
            seed.Messages.Add(CreateMessage(conversation.Id, attachment.Id));
            await seed.SaveChangesAsync();
        }

        // Act
        await using var command = CreateContext();
        command.Messages.Add(CreateMessage(conversation.Id, attachment.Id));

        // Assert
        await Assert.ThrowsAsync<DbUpdateException>(() => command.SaveChangesAsync());
    }

    [Trait("Category", "Docker")]
    [Fact]
    public async Task SaveChanges_WithUnknownAttachmentId_ThrowsDbUpdateException()
    {
        // Arrange
        var conversation = CreateConversation();
        await using (var seed = CreateContext())
        {
            seed.Conversations.Add(conversation);
            await seed.SaveChangesAsync();
        }

        // Act
        await using var command = CreateContext();
        command.Messages.Add(CreateMessage(conversation.Id, Guid.NewGuid()));

        // Assert
        await Assert.ThrowsAsync<DbUpdateException>(() => command.SaveChangesAsync());
    }

    private ChatbotDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ChatbotDbContext>()
            .UseNpgsql(_container.GetConnectionString())
            .Options;
        return new ChatbotDbContext(options);
    }

    private static Conversation CreateConversation() => new()
    {
        Id = Guid.NewGuid(),
        UserId = DefaultUser.Id,
        Title = "Persistence Test",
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

    private static Message CreateMessage(Guid conversationId, Guid attachmentId) => new()
    {
        Id = Guid.NewGuid(),
        ConversationId = conversationId,
        Role = "user",
        Content = "Question",
        AttachmentId = attachmentId,
        CreatedAt = DateTime.UtcNow
    };
}
