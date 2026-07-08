namespace Domain.Constants;

/// <summary>
/// Identificador fixo do utilizador único do MVP.
/// Sem autenticação -> todos os use cases usam este UUID.
/// </summary>
public static class DefaultUser
{
    /// <summary>
    /// UUID fixo seedado na migration inicial.
    /// Não alterar após migration aplicada em produção.
    /// </summary>
    public static readonly Guid Id = new("00000000-0000-0000-0000-000000000001");

    /// <summary>
    /// Email fictício para o utilizador único.
    /// </summary>
    public const string Email = "local@chatbot.com";
}