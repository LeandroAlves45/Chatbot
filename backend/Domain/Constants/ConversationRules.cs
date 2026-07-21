namespace Domain.Constants;

/// <summary>
/// Regras partilhadas por criação, rename, persistência e frontend.
/// </summary>
public static class ConversationRules
{
    /// <summary>
    /// Título da conversa com máximo de 200 caracteres.
    /// </summary>
    public const int MaxTitleLength = 200;

    /// <summary>
    /// Título padrão para conversas que contêm apenas uma imagem.
    /// </summary>
    public const string ImageOnlyTitle = "Nova conversa com imagem";
}
