namespace Domain.Entities;

/// <summary>
/// Mensagem individual numa conversa (utilizador ou Claude).
/// </summary>
public class Message
{
    /// <inheritdoc />
    public Guid Id { get; set; }

    /// <summary>
    /// FK para a conversa à qual a mensagem pertence.
    /// </summary>
    public Guid ConversationId { get; set; }

    /// <summary>
    /// Papel: "user" ou "assistant".
    /// </summary>
    public required string Role { get; set; }

    /// <summary>
    /// Conteúdo da mensagem.
    /// </summary>
    public required string Content { get; set; }

    /// <summary>
    /// URL de Attachment, se houver. Nullable no MVP.
    /// </summary>
    public Guid? AttachmentId { get; set; }

    /// <summary>
    /// URL da imagem anexada. Nullable no MVP.
    /// </summary>
    public string? ImageUrl { get; set; }

    /// <summary>
    /// Data de criação da mensagem.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Navegação para a conversa à qual a mensagem pertence.
    /// </summary>
    public Conversation? Conversation { get; set; }

    /// <summary>
    /// Navegação para o anexo associado à mensagem, se houver.
    /// </summary>
    public Attachment? Attachment { get; set; }
}
