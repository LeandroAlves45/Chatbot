namespace Domain.Entities;

/// <summary>
/// Metadata persistida de um objeto privado associado a uma conversa.
/// O conteúdo binário permanece no Supabase Storage.
/// </summary>
public sealed class Attachment
{
    public Guid Id { get; set; }
    public Guid ConversationId { get; set; }
    public required string StoragePath { get; set; }
    public required string ContentType { get; set; }
    public long SizeInBytes { get; set; }
    public DateTime CreatedAt { get; set; }
    public Conversation? Conversation { get; set; }
    public Message? Message { get; set; }
}
