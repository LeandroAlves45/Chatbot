using Xunit;
using Domain.Entities;

namespace Tests.Unit.Domain;

public class ConversationTests
{

    /// <summary>
    /// Cria uma conversa válida com datas controláveis para testes de domínio.
    /// </summary>
    private static Conversation CreateConversation(
        string title = "Original Title",
        DateTime? updatedAt = null)
    {
        return new Conversation
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Title = title,
            Messages = [],
            CreatedAt = DateTime.UtcNow.AddDays(-2),
            UpdatedAt = updatedAt ?? DateTime.UtcNow.AddDays(-1)
        };
    }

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

    [Fact]
    public void Rename_WithValidTitle_UpdatesTitleAndUpdatedAt()
    {
        // Arrange
        var previousUpdatedAt = DateTime.UtcNow.AddDays(-1);
        var conversation = CreateConversation(updatedAt: previousUpdatedAt);

        // Act
        conversation.Rename("Updated Title");

        // Assert
        // Uma comparação composta mantém uma única asserção e verifica ambos os valores.
        Assert.Equal(
            ("Updated Title", true),
            (conversation.Title, conversation.UpdatedAt > previousUpdatedAt)
        );
    }

    [Fact]
    public void Rename_WithEmptyTitle_ThrowsArgumentException()
    {
        // Arrange
        var conversation = CreateConversation();

        // Act & Assert
        Assert.Throws<ArgumentException>(
            () => conversation.Rename(string.Empty)
        );
    }

    [Fact]
    public void Rename_WithWhitespaceOnlyTitle_ThrowsArgumentException()
    {
        // Arrange
        var conversation = CreateConversation();

        // Act & Assert
        Assert.Throws<ArgumentException>(
            () => conversation.Rename("   ")
        );
    }

    [Fact]
    public void Rename_WithTittleExceedingMaxLength_ThrowsArgumentNullException()
    {
        // Arrange
        var conversation = CreateConversation();
        var title = new string('a', 201);

        // Act & Assert
        Assert.Throws<ArgumentException>(
            () => conversation.Rename(title)
        );
    }

    [Fact]
    public void Rename_TrimsWhitespaceFromTitle()
    {
        // Arrange
        var conversation = CreateConversation();

        // Act
        conversation.Rename("   Trimmed Title   ");

        // Assert
        Assert.Equal("Trimmed Title", conversation.Title);
    }

    [Fact]
    public void AddMessage_WithAssistantAttachment_ThrowsArgumentException()
    {
        // Arrange
        var conversation = CreateConversation();

        // Act
        var exception = Assert.Throws<ArgumentException>(() =>
            conversation.AddMessage("assistant", "Response", Guid.NewGuid())
        );

        // Assert
        Assert.Equal("Assistant messages cannot contain attachments.", exception.Message);
    }

    [Fact]
    public void AddMessage_WithEmptyAttachmentId_ThrowsArgumentException()
    {
        // Arrange
        var conversation = CreateConversation();

        // Act
        var exception = Assert.Throws<ArgumentException>(() =>
            conversation.AddMessage("user", "Question", Guid.Empty)
        );

        // Assert
        Assert.Equal("Attachment identifier cannot be empty.", exception.Message);
    }

    [Fact]
    public void AddMessage_WithNullContent_ThrowsArgumentNullException()
    {
        // Arrange
        var conversation = CreateConversation();

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
            conversation.AddMessage("user", null!, Guid.NewGuid())
        );
    }

    [Fact]
    public void AddMessage_WithAttachmentAndEmptyContent_AddsUserMessage()
    {
        // Arrange
        var conversation = CreateConversation();
        var attachmentId = Guid.NewGuid();

        // Act
        var message = conversation.AddMessage("user", string.Empty, attachmentId);

        // Assert
        Assert.Equal(
            (string.Empty, attachmentId, "user"),
            (message.Content, message.AttachmentId, message.Role)
        );
    }
}
