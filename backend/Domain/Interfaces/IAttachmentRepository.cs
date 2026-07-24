using Domain.Entities;

namespace Domain.Interfaces;

/// <summary>
/// Contrato de metadata de anexos. O conteúdo binário pertence ao storage service.
/// </summary>
public interface IAttachmentRepository
{
    Task<Attachment?> GetByIdAsync(
        Guid attachmentId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Attachment>> GetByConversationIdAsync(
    Guid conversationId,
    CancellationToken cancellationToken = default);

    Task<Attachment?> GetAvailableAsync(
        Guid attachmentId,
        Guid conversationId,
        CancellationToken cancellationToken = default);

    Task<long> GetTotalSizeAsync(
        Guid conversationId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Attachment>> GetOrphansCreatedBeforeAsync(
        DateTime cutoff,
        CancellationToken cancellationToken = default);

    void Add(Attachment attachment);
    void Remove(Attachment attachment);
}
