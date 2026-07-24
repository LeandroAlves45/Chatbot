using Domain.Entities;
using Infrastructure.Database;
using Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Tests.Integration.Persistence;

public sealed class AttachmentRepositoryTests
{
    [Fact]
    public async Task GetAvailableAsync_WithUnassociatedAttachmentInConversation_ReturnsAttachment()
    {
        // Arrange
        var options = CreateOptions();
        var conversation = CreateConversation();
        var attachment = CreateAttachment(conversation.Id);
        conversation.Attachments.Add(attachment);
        await SeedAsync(options, conversation);
        await using var query = new ChatbotDbContext(options);

        // Act
        var result = await new AttachmentRepository(query).GetAvailableAsync(
            attachment.Id,
            conversation.Id
        );

        // Assert
        Assert.Equal(attachment.Id, result?.Id);
    }

    [Fact]
    public async Task GetAvailableAsync_WithAttachmentFromAnotherConversation_ReturnsNull()
    {
        // Arrange
        var options = CreateOptions();
        var conversation = CreateConversation();
        var attachment = CreateAttachment(conversation.Id);
        conversation.Attachments.Add(attachment);
        var message = conversation.AddMessage("user", "Question", attachment.Id);
        message.Attachment = attachment;
        await SeedAsync(options, conversation);
        await using var query = new ChatbotDbContext(options);

        // Act
        var result = await new AttachmentRepository(query).GetAvailableAsync(
            attachment.Id,
            conversation.Id
        );

        // Assert
        Assert.Null(result);
    }

    private static DbContextOptions<ChatbotDbContext> CreateOptions() =>
        new DbContextOptionsBuilder<ChatbotDbContext>()
            .UseInMemoryDatabase($"attachments-{Guid.NewGuid()}")
            .Options;

    private static async Task SeedAsync(
        DbContextOptions<ChatbotDbContext> options,
        Conversation conversation
    )
    {
        await using var context = new ChatbotDbContext(options);
        await context.Database.EnsureCreatedAsync();
        context.Conversations.Add(conversation);
        await context.SaveChangesAsync();
    }

    private static Conversation CreateConversation() => new()
    {
        Id = Guid.NewGuid(),
        UserId = Guid.NewGuid(),
        Title = "Test Conversation",
        CreatedAt = DateTime.UtcNow.AddMinutes(-1),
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
