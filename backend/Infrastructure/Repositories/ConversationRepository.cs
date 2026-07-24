using Domain.Entities;
using Domain.Interfaces;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

/// <summary>
/// Implementa a persistência de conversas e mensagens com EF Core.
/// </summary>
public class ConversationRepository : IConversationRepository
{
    private readonly ChatbotDbContext _context;

    public ConversationRepository(ChatbotDbContext context)
    {
        _context = context;
    }

    /// <inheritdoc />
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

    /// <inheritdoc />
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

    /// <inheritdoc />
    public Task DeleteAsync(Conversation conversation, CancellationToken cancellationToken = default)
    {
        _context.Conversations.Remove(conversation);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<bool> ExistsAsync(
        Guid conversationId,
        CancellationToken cancellationToken = default
    ) => _context.Conversations.AnyAsync(
        conversation => conversation.Id == conversationId,
        cancellationToken
    );

    /// <inheritdoc />
    public async Task<IReadOnlyList<Message>> GetMessagePageAsync(
        Guid conversationId,
        DateTime? beforeCreatedAt,
        Guid? beforeId,
        int take,
        CancellationToken cancellationToken = default
    )
    {
        var query = _context.Messages
            .AsNoTracking()
            .Where(message => message.ConversationId == conversationId);

        if (beforeCreatedAt.HasValue && beforeId.HasValue)
        {
            query = query.Where(message =>
                EF.Functions.LessThan(
                    ValueTuple.Create(
                        message.CreatedAt,
                        message.Id
                    ),
                    ValueTuple.Create(
                        beforeCreatedAt.Value,
                        beforeId.Value
                    )
                )
            );
        }

        var newestFirst = await query
            .OrderByDescending(message => message.CreatedAt)
            .ThenByDescending(message => message.Id)
            .Take(take + 1)
            .ToListAsync(cancellationToken);

        newestFirst.Reverse();
        return newestFirst;
    }
}
