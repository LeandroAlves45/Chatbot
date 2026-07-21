using Domain.Entities;
using Domain.Interfaces;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

/// <summary>
/// Implementação IConversationRepository usando EF Core / PostgreSQL
/// </summary>
public class ConversationRepository : IConversationRepository
{
    private readonly ChatbotDbContext _context;

    /// <summary>
    /// Injeta o DbContext via DI
    /// </summary>
    public ConversationRepository(ChatbotDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Obtêm uma conversa por ID, incluindo as suas mensagens. Null se não encontrada.
    /// Include traz as mensagens associadas -> precisamos delas para
    /// montar o histórico a enviar ao Claude em SendMessageUseCase.
    /// </summary>
    public Task<Conversation?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default
    ) => _context.Conversations
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    /// <inheritdoc />
    public Task<Conversation?> GetByIdWithMessagesAsync(
        Guid id,
        CancellationToken cancellationToken = default
    ) => _context.Conversations
            .Include(conversation => conversation.Messages)
                .ThenInclude(message => message.Attachment)
            .FirstOrDefaultAsync(
                conversation => conversation.Id == id,
                cancellationToken);

    /// <summary>
    /// Obtêm todas as conversas com utilizador, sem mensagens (lista leve para sidebar).
    /// AsNoTracking: não precisa de tracking das entidades, porque não vamos modificá-las.
    /// Sem Include(Messages) —> a sidebar só precisa de título e datas. Sem over-fetching.
    /// </summary>
    public async Task<IReadOnlyList<Conversation>> GetAllByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default
    ) => await _context.Conversations
        .AsNoTracking()
        .Where(c => c.UserId == userId)
        .OrderByDescending(c => c.UpdatedAt)
        .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public void Add(Conversation conversation)
    {
        _context.Conversations.Add(conversation);
    }

    /// <summary>
    /// Remove uma conversa e, por cascade (configurado no ChatbotDbContext),
    /// todas as suas mensagens associadas.
    /// </summary>
    public Task DeleteAsync(Conversation conversation, CancellationToken cancellationToken = default)
    {
        _context.Conversations.Remove(conversation);
        return Task.CompletedTask;
    }
}
