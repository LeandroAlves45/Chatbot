using Xunit;
using Domain.Entities;

namespace Tests.Unit.Domain;

public class ConversationTests
{
    [Fact]
    public void AddMessage_WithRoleAndValidContent_AddsMessageToTheList()
    {
        // Arrange
        var conversation = new Conversation
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Title = "New Conversation",
            Messages = new List<Message>()
        };

        // Act
        conversation.AddMessage("user", "Hello, how are you?", null);

        // Assert: (Verificar se o estado da entidade mudou conforme esperado)
        Assert.Single(conversation.Messages);

        // Convertemos para List ou usamos o ElementAt para inspecionar o índice 0 de forma segura
        var firstMessage = conversation.Messages.First();

        Assert.Equal("user", firstMessage.Role);
        Assert.Equal("Hello, how are you?", firstMessage.Content);
    }

    [Fact]
    public void AddMessage_WithInvalidRole_ThrowsArgumentException()
    {
        // Arrange
        var conversation = new Conversation
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Title = "New Conversation",
            Messages = new List<Message>()
        };

        // Act & Assert
        Assert.Throws<ArgumentException>(() => conversation.AddMessage("system", "text", null));
    }

    [Fact]
    public void AddMessage_WithEmptyContent_ThrowsArgumentException()
    {
        // Arrange
        var conversation = new Conversation
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Title = "New Conversation",
            Messages = new List<Message>()
        };

        // Act & Assert
        Assert.Throws<ArgumentException>(() => conversation.AddMessage("user", string.Empty, null));
    }

    [Fact]
    public void AddMessage_ToAddMessage_UpdateUpdatedAt()
    {
        // Arrange
        var conversation = new Conversation
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Title = "New Conversation",
            Messages = new List<Message>(),
            UpdatedAt = DateTime.UtcNow.AddDays(-1)
        };

        // Act
        conversation.AddMessage("user", "Hello, how are you?", null);

        // Assert: (Verificar se a propriedade UpdatedAt foi atualizada)
        Assert.True(conversation.UpdatedAt > DateTime.UtcNow.AddMinutes(-1));
    }
}