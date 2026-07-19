using Domain.Constants;
using Domain.Entities;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Tests.Integration.Persistence;

/// <summary>
/// Verifica que UnitOfWork delega a persistência no ChatbotDbContext e devolve o número
/// de entradas efetivamente guardadas.
/// </summary>
public class UnitOfWorkTests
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

    [Fact]
    public async Task SaveChangesAsync_WithPendingConversation_PersistsAndReturnsAffectedEntryCount()
    {
        // Arrange
        var options = CreateOptions($"ChatbotDb_TestTwo_{Guid.NewGuid()}");
        var fixedDate = new DateTime(2026, 7, 19, 14, 0, 0, DateTimeKind.Utc);

        var conversation = new Conversation
        {
            Id = Guid.NewGuid(),
            UserId = DefaultUser.Id,
            Title = "Test Conversation",
            CreatedAt = fixedDate.AddHours(-1), // Assume que a criação ocorreu uma hora antes da atualização
            UpdatedAt = fixedDate
        };


        using (var commandContext = CreateContext(options))
        {
            var unitOfWork = new UnitOfWork(commandContext);

            commandContext.Conversations.Add(conversation);
            var affectedEntries = await unitOfWork.SaveChangesAsync();
            Assert.Equal(1, affectedEntries);
        }

        using (var verificationContext = CreateContext(options))
        {
            var savedConversation = await verificationContext.Conversations.FindAsync(conversation.Id);
            Assert.NotNull(savedConversation);
            Assert.Equal("Test Conversation", savedConversation.Title);
        }
    }

    [Fact]
    public async Task SaveChangesAsync_WithNoPendingChanges_ReturnsZero()
    {
        // Arrange
        var options = CreateOptions($"ChatbotDb_TestThree_{Guid.NewGuid()}");

        using (var context = CreateContext(options))
        {
            var unitOfWork = new UnitOfWork(context);

            // Act
            var affectedEntries = await unitOfWork.SaveChangesAsync();

            // Assert
            Assert.Equal(0, affectedEntries);
        }
    }
}

