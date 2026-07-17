namespace Application.Common;

/// <summary>
/// Convenção central de chaves de cache e respetivos tempos de vida (TTL) para cada tipo de dado.
/// </summary>
public static class CacheKeys
{
    /// <summary>
    /// TTL da lista de conversas (GetConversationsUseCase)
    /// </summary>
    public static readonly TimeSpan ConversationsListTTL = TimeSpan.FromMinutes(30);

    /// <summary>
    /// TTL das mensagens de uma conversa (GetMessagesUseCase)
    /// </summary>
    public static readonly TimeSpan ConversationsMessagesTTL = TimeSpan.FromHours(1);

    /// <summary>
    /// Chave de cache para a lista de conversas do utilizador MVP.
    /// </summary>
    public const string ConversationsList = "conversations:list";

    /// <summary>
    /// Chave de cache para as mensagens de uma conversa específica.
    /// </summary>
    public static string ConversationsMessages(Guid conversationId) => $"conversation:{conversationId}:messages";
}
