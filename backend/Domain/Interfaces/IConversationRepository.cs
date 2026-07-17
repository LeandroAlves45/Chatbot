using Domain.Entities;

namespace Domain.Interfaces;

/// <summary>
/// Contrato de acesso a dados para Conversation
/// Implementado em Infrastructure usando EF Core
/// </summary>
public interface IConversationRepository
{
    /// <summary>
    /// Obtêm uma conversa por ID. Usado em Rename, Delete e validações que não precisam
    /// do histórico de mensagens completo
    /// </summary>
    Task<Conversation?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtêm a conversa com mensagens para os fluxos de chat e histórico.
    /// A Application continua responsável pela ordenação final observável.
    /// </summary>
    Task<Conversation?> GetByIdWithMessagesAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtêm todas as conversas com utilizador, sem mensagens (lista leve para sidebar).
    /// </summary>
    Task<IReadOnlyList<Conversation>> GetAllByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adiciona uma nova conversa ao contexto (ainda não grava na BD)
    /// </summary>
    void Add(Conversation conversation);

    /// <summary>
    /// Remove uma conversa e, por cascade (configurado no ChatbotDbContext),
    /// todas as suas mensagens associadas.
    /// </summary>
    Task DeleteAsync(Conversation conversation, CancellationToken cancellationToken = default);
}
