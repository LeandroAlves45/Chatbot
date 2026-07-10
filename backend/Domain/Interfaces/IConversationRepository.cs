using Domain.Entities;

namespace Domain.Interfaces;

/// <summary>
/// Contrato de acesso a dados para Conversation
/// Implementado em Infrastructure usando EF Core
/// </summary>
public interface IConversationRepository
{
    /// <summary>
    /// Obtêm uma conversa por ID, incluindo as suas mensagens. Null se não encontrada.
    /// </summary>
    Task<Conversation?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtêm todas as conversas com utilizador, sem mensagens (lista leve para sidebar).
    /// </summary>
    Task<IReadOnlyList<Conversation>> GetAllByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adiciona uma nova conversa ao contexto (ainda não grava na BD)
    /// </summary>
    void Add(Conversation conversation);

    /// <summary>
    /// TODO: Implementar quando tiver implementado a exclusão de mensagens
    /// Apaga uma conversa e todas as suas mensagens
    /// </summary>
    //Task DeleteAsync(Conversation conversation, CancellationToken cancellationToken = default);
}