using Domain.Entities;

namespace Domain.Interfaces;

/// <summary>
/// Define as operações de persistência necessárias aos casos de uso de conversas.
/// </summary>
public interface IConversationRepository
{
    /// <summary>
    /// Obtém uma conversa sem carregar o histórico de mensagens.
    /// </summary>
    Task<Conversation?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtém uma conversa com mensagens e anexos para construir o contexto Anthropic.
    /// </summary>
    Task<Conversation?> GetByIdWithMessagesAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtém as conversas de um utilizador sem carregar mensagens.
    /// </summary>
    Task<IReadOnlyList<Conversation>> GetAllByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adiciona uma conversa à unidade de trabalho atual.
    /// </summary>
    void Add(Conversation conversation);

    /// <summary>
    /// Marca uma conversa para eliminação pela unidade de trabalho atual.
    /// </summary>
    Task DeleteAsync(Conversation conversation, CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifica se uma conversa existe.
    /// </summary>
    Task<bool> ExistsAsync(
        Guid conversationId,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Obtém uma página cronológica através de um cursor composto exclusivo.
    /// </summary>
    Task<IReadOnlyList<Message>> GetMessagePageAsync(
        Guid conversationId,
        DateTime? beforeCreatedAt,
        Guid? beforeId,
        int take,
        CancellationToken cancellationToken = default
    );
}
