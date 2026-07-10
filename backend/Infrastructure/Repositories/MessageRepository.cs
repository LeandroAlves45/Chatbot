using Domain.Entities;
using Domain.Interfaces;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

/// <summary>
/// Implementação IMessageRepository usando EF Core / PostgreSQL
/// </summary>
public class MessageRepository : IMessageRepository
{
    private readonly ChatbotDbContext _context;

    /// <summary>
    /// Injeta o DbContext via DI
    /// </summary>
    public MessageRepository(ChatbotDbContext context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Message>> GetByConversationIdAsync(
        Guid conversationId,
        CancellationToken cancellationToken = default
    ) => await _context.Messages
        .AsNoTracking()
        .Where(m => m.ConversationId == conversationId)
        .OrderBy(m => m.CreatedAt)
        .ToListAsync(cancellationToken);
}