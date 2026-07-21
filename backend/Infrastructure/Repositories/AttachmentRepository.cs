using Domain.Entities;
using Domain.Interfaces;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

/// <summary>
/// Implementação EF Core das queries de metadata de anexos.
/// </summary>
public sealed class AttachmentRepository : IAttachmentRepository
{
    private readonly ChatbotDbContext _context;

    public AttachmentRepository(ChatbotDbContext context)
    {
        _context = context;
    }

    public Task<Attachment?> GetByIdAsync(
        Guid attachmentId,
        CancellationToken cancellationToken = default) =>
        _context.Attachments
            .AsNoTracking()
            .FirstOrDefaultAsync(
                attachment => attachment.Id == attachmentId,
                cancellationToken);

    public async Task<IReadOnlyList<Attachment>> GetByConversationIdAsync(
        Guid conversationId,
        CancellationToken cancellationToken = default) =>
        await _context.Attachments
            .AsNoTracking()
            .Where(attachment => attachment.ConversationId == conversationId)
            .OrderBy(attachment => attachment.CreatedAt)
            .ToListAsync(cancellationToken);

    public Task<Attachment?> GetAvailableAsync(
        Guid attachmentId,
        Guid conversationId,
        CancellationToken cancellationToken = default) =>
        _context.Attachments
            .FirstOrDefaultAsync(
                attachment =>
                    attachment.Id == attachmentId
                    && attachment.ConversationId == conversationId
                    && attachment.Message == null,
                cancellationToken);

    public Task<long> GetTotalSizeAsync(
        Guid conversationId,
        CancellationToken cancellationToken = default) =>
        _context.Attachments
            .Where(attachment => attachment.ConversationId == conversationId)
            .SumAsync(attachment => attachment.SizeInBytes, cancellationToken);

    public async Task<IReadOnlyList<Attachment>> GetOrphansCreatedBeforeAsync(
        DateTime cutoff,
        CancellationToken cancellationToken = default) =>
        await _context.Attachments
            .Where(attachment =>
                attachment.CreatedAt < cutoff
                && attachment.Message == null)
            .OrderBy(attachment => attachment.CreatedAt)
            .ToListAsync(cancellationToken);

    public void Add(Attachment attachment) => _context.Attachments.Add(attachment);

    public void Remove(Attachment attachment) => _context.Attachments.Remove(attachment);
}
