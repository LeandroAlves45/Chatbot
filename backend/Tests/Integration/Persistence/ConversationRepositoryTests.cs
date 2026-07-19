using Domain.Constants;
using Domain.Entities;
using Infrastructure.Database;
using Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Tests.Integration.Persistence;

/// <summary>
/// Verifica as queries e alterações de estado de ConversationRepository através de
/// contextos EF Core independentes ligados à mesma base InMemory por teste.
/// </summary>
public class ConversationRepositoryTests
{
    /// <summary>
    /// Configura uma base InMemory isolada através de um nome único por teste.
    /// </summary>
    private static DbContextOptions<ChatbotDbContext> CreateOptions(string databaseName)
    {
        // Configura as opções do contexto para usar uma base de dados em memória isolada por nome
        return new DbContextOptionsBuilder<ChatbotDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;
    }

    /// <summary>
    /// Cria um contexto novo para impedir que o ChangeTracker de outra fase
    /// influencie o comportamento observado pelo teste.
    /// </summary>
    private static ChatbotDbContext CreateContext(DbContextOptions<ChatbotDbContext> options)
    {
        // Instancia o contexto, garante a criação do schema e retorna a instância limpa
        var context = new ChatbotDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }

    private static Conversation CreateConversation(Guid userId, string title, DateTime updatedAt)
    {
        // Instancia uma entidade Conversation com os parâmetros fornecidos
        return new Conversation
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Title = title,
            CreatedAt = updatedAt.AddHours(-1), // Assume que a criação ocorreu uma hora antes da atualização
            UpdatedAt = updatedAt
        };
    }

    [Fact]
    public async Task GetByIdAsync_WithExistingConversation_ReturnsConversationWithoutMessages()
    {
        // Arrange
        var options = CreateOptions($"ChatbotDb_Test_{Guid.NewGuid()}");

        // Define uma data fixa e determinística para o teste
        var fixedDate = new DateTime(2026, 7, 19, 14, 0, 0, DateTimeKind.Utc);
        var conversation = CreateConversation(DefaultUser.Id, "Test Conversation", fixedDate);
        conversation.AddMessage("user", "Message", null);

        using (var seedContext = CreateContext(options))
        {
            seedContext.Conversations.Add(conversation);
            await seedContext.SaveChangesAsync();
        }

        // O queryContext inicia completamente limpo e sem tracking das entidades anteriores
        using (var queryContext = CreateContext(options))
        {
            var repository = new ConversationRepository(queryContext);

            // Act
            var result = await repository.GetByIdAsync(conversation.Id);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(conversation.Id, result.Id);
            Assert.Empty(result.Messages); // Verifica que as mensagens não foram carregadas
        }
    }

    [Fact]
    public async Task GetByIdAsync_WithUnknownId_ReturnsNull()
    {
        // Arrange
        var options = CreateOptions($"ChatbotDb_Test_{Guid.NewGuid()}");

        using (var queryContext = CreateContext(options))
        {
            var repository = new ConversationRepository(queryContext);

            // Act
            var result = await repository.GetByIdAsync(Guid.NewGuid());

            // Assert
            Assert.Null(result);
        }
    }

    [Fact]
    public async Task GetByIdWithMessagesAsync_WithPersistedMessages_IncludesMessages()
    {
        // Arrange
        var options = CreateOptions($"ChatbotDb_Test_{Guid.NewGuid()}");

        var conversation = CreateConversation(DefaultUser.Id, "Conversation 1", DateTime.UtcNow);
        conversation.AddMessage("user", "Message 1", null);
        conversation.AddMessage("user", "Message 2", null);

        using (var seedContext = CreateContext(options))
        {
            seedContext.Conversations.Add(conversation);
            await seedContext.SaveChangesAsync();
        }

        using (var queryContext = CreateContext(options))
        {
            var repository = new ConversationRepository(queryContext);

            // Act
            var result = await repository.GetByIdWithMessagesAsync(conversation.Id);


            // Assert
            Assert.NotNull(result);
            Assert.Equal(2, result.Messages.Count);
            Assert.Contains(result.Messages, messages => messages.Content == "Message 1");
            Assert.Contains(result.Messages, messages => messages.Content == "Message 2");
        }
    }

    [Fact]
    public async Task GetAllByUserIdAsync_WithMultipleConversations_ReturnsNewestFirst()
    {
        // Arrange
        var options = CreateOptions($"ChatbotDb_Test_{Guid.NewGuid()}");

        var baseDate = new DateTime(2026, 7, 19, 14, 0, 0, DateTimeKind.Utc);
        var oldestDate = baseDate.AddDays(-2);
        var newestDate = baseDate.AddDays(2);

        var conversationIntermediate = CreateConversation(DefaultUser.Id, "Intermediate Conversation", baseDate);
        var conversationOldest = CreateConversation(DefaultUser.Id, "Oldest Conversation", oldestDate);
        var conversationNewest = CreateConversation(DefaultUser.Id, "Newest Conversation", newestDate);

        using (var seedContext = CreateContext(options))
        {
            seedContext.Conversations.AddRange(conversationIntermediate, conversationOldest, conversationNewest);
            await seedContext.SaveChangesAsync();
        }

        using (var queryContext = CreateContext(options))
        {
            var repository = new ConversationRepository(queryContext);

            // Act
            var result = await repository.GetAllByUserIdAsync(DefaultUser.Id);

            // Assert
            Assert.NotNull(result);

            // Garantimos que todas as 3 conversas foram retornadas
            var resultList = result.ToList();
            Assert.Equal(3, resultList.Count);

            Assert.Collection(resultList,
                first => Assert.Equal("Newest Conversation", first.Title),
                second => Assert.Equal("Intermediate Conversation", second.Title),
                third => Assert.Equal("Oldest Conversation", third.Title)
            );
        }
    }

    [Fact]
    public async Task GetAllByUserIdAsync_WithOtherUsers_ExcludesTheirConversations()
    {
        // Arrange
        var options = CreateOptions($"ChatbotDb_Test_{Guid.NewGuid()}");
        var fixedDate = new DateTime(2026, 7, 19, 14, 0, 0, DateTimeKind.Utc);

        var conversationUser1 = CreateConversation(DefaultUser.Id, "User 1 Conversation", fixedDate);
        var conversationUser2 = CreateConversation(Guid.NewGuid(), "User 2 Conversation", fixedDate);

        using (var seedContext = CreateContext(options))
        {
            seedContext.Conversations.AddRange(conversationUser1, conversationUser2);
            await seedContext.SaveChangesAsync();
        }

        using (var queryContext = CreateContext(options))
        {
            var repository = new ConversationRepository(queryContext);

            // Act
            var result = await repository.GetAllByUserIdAsync(conversationUser1.UserId);

            // Assert
            Assert.NotNull(result);

            var resultList = result.ToList();
            Assert.Single(resultList); // Verifica que apenas uma conversa foi retornada

            Assert.Collection(resultList, conversation =>
            {
                Assert.Equal(conversationUser1.Id, conversation.Id);
                Assert.Equal(conversationUser1.UserId, conversation.UserId);
                Assert.Equal("User 1 Conversation", conversation.Title);
            });
        }
    }

    [Fact]
    public async Task Add_WithNewConversation_PersistsSuccessfully()
    {
        // Arrange
        var options = CreateOptions($"ChatbotDb_Test_{Guid.NewGuid()}");
        var fixedDate = new DateTime(2026, 7, 19, 14, 0, 0, DateTimeKind.Utc);
        var newConversation = CreateConversation(DefaultUser.Id, "New Conversation", fixedDate);


        using (var commandContext = CreateContext(options))
        {
            var repository = new ConversationRepository(commandContext);

            repository.Add(newConversation);
            await commandContext.SaveChangesAsync();
        }

        // Um contexto independente demonstra persistência real e não apenas tracking local.
        using (var verificationContext = CreateContext(options))
        {
            var persistedConversation = await verificationContext.Conversations
                .FindAsync(newConversation.Id);

            Assert.NotNull(persistedConversation);
            Assert.Equal("New Conversation", persistedConversation.Title);
        }
    }

    [Fact]
    public async Task DeleteAsync_WithExistingConversation_RemovesPersistedConversation()
    {
        // Arrange
        var options = CreateOptions($"ChatbotDb_Test_{Guid.NewGuid()}");
        var fixedDate = new DateTime(2026, 7, 19, 14, 0, 0, DateTimeKind.Utc);
        var conversation = CreateConversation(DefaultUser.Id, "Conversation to Delete", fixedDate);

        using (var seedContext = CreateContext(options))
        {
            seedContext.Conversations.Add(conversation);
            await seedContext.SaveChangesAsync();
        }

        using (var commandContext = CreateContext(options))
        {
            var repository = new ConversationRepository(commandContext);

            var loadedConversation = await repository.GetByIdAsync(conversation.Id);

            Assert.NotNull(loadedConversation); // Verifica que a conversa existe antes da exclusão

            // Act
            await repository.DeleteAsync(loadedConversation);
            await commandContext.SaveChangesAsync();
        }

        using (var verificationContext = CreateContext(options))
        {
            var deletedConversation = await verificationContext.Conversations
                .FindAsync(conversation.Id);

            Assert.Null(deletedConversation); // Verifica que a conversa foi removida
        }
    }
}


