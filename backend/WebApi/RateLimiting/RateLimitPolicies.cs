namespace WebApi.RateLimiting;

/// <summary>
/// Nomes estáveis partilhados pela configuração e pelos endpoints.
/// </summary>
public static class RateLimitPolicies
{
    /// <summary>
    /// Política aplicada a pedidos que iniciam streams Anthropic.
    /// </summary>
    public const string Anthropic = "anthropic";

    /// <summary>
    /// Política aplicada a uploads de anexos.
    /// </summary>
    public const string Attachments = "attachments";
}
