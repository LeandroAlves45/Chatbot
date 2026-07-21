namespace Infrastructure.ExternalServices;

/// <summary>
/// Configuração obrigatória do bucket privado usado apenas pelo backend.
/// </summary>
public sealed class SupabaseStorageOptions
{
    public const string SectionName = "Storage";

    /// <summary>
    /// URL do Supabase Storage
    /// </summary>
    public string SupabaseUrl { get; init; } = string.Empty;

    /// <summary>
    /// Chave de serviço do Supabase Storage.
    /// </summary>
    public string SecretKey { get; init; } = string.Empty;

    /// <summary>
    /// Nome do bucket privado usado apenas pelo backend.
    /// </summary>
    public string Bucket { get; init; } = "chat-attachments";
}
