namespace Application.Common;

/// <summary>
/// Define a chave e o tempo de vida da lista de conversas em cache.
/// </summary>
public static class CacheKeys
{
    /// <summary>
    /// Tempo máximo durante o qual a lista de conversas pode permanecer em cache.
    /// </summary>
    public static readonly TimeSpan ConversationsListTTL = TimeSpan.FromMinutes(30);

    /// <summary>
    /// Chave partilhada pela leitura e invalidação da lista de conversas.
    /// </summary>
    public const string ConversationsList = "conversations:list";
}
