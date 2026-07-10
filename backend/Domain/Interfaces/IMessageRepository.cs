using Domain.Entities;

namespace Domain.Interfaces;

/// <summary>
/// Contrato de acesso a dados para Message
/// Implementado em Infrastructure usando EF Core
/// </summary>
public interface IMessageRepository
{
    /// <summary>
    /// Obtêm todas as mensagens de uma conversa, ordenadas por CreatedAt ascendente
    /// </summary>
    Task<IReadOnlyList<Message>> GetByConversationIdAsync(Guid conversationId, CancellationToken cancellationToken = default);
}