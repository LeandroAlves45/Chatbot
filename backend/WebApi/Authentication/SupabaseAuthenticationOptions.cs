namespace WebApi.Authentication;

/// <summary>
/// Representa a configuração necessária para validar tokens emitidos pelo Supabase Auth.
/// </summary>
public sealed class SupabaseAuthenticationOptions
{
    public const string SectionName = "Authentication";

    /// <summary>
    /// URL base do projeto Supabase, sem incluir o caminho do "issuer"
    /// </summary>
    public string SupabaseUrl { get; set; } = string.Empty;

    /// <summary>
    /// Subject autorizado a usar os endpoints pessoais da aplicação.
    /// </summary>
    public string AllowedUserId { get; set; } = string.Empty;
}
