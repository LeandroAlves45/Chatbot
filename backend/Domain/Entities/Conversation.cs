using Domain.Constants;

namespace Domain.Entities;

/// <summary>
/// Agrupa mensagens numa conversa com Claude.
/// </summary>
public class Conversation
{
    /// <inheritdoc />
    public Guid Id { get; set; }

    /// <summary>
    /// FK para o utilizador dono da conversa.
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Título visível na sidebar.
    /// </summary>
    public required string Title { get; set; }

    /// <summary>
    /// Data de criação da conversa.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Data de última modificação da conversa.
    /// </summary>
    public DateTime UpdatedAt { get; set; }

    /// <summary>
    /// Navegação para o utilizador dono da conversa.
    /// </summary>
    public User? User { get; set; }

    /// <summary>
    /// Mensagens pertencentes à conversa.
    /// </summary>
    public ICollection<Message> Messages { get; set; } = [];

    /// <summary>
    /// Adiciona uma mensagem, permitindo texto vazio apenas numa mensagem de utilizador
    /// que tenha um anexo válido.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// Lançada quando role, conteúdo ou associação do anexo violam as invariantes.
    /// </exception>
    public Message AddMessage(string role, string content, Guid? attachmentId)
    {
        // Validação de invariante do domínio —> isto NUNCA deve acontecer
        // se o caller (use case) já validou com FluentValidation antes.
        // É uma segunda linha de defesa, não a primeira.
        if (role is not "user" and not "assistant")
            throw new ArgumentException("Role must be either 'user' or 'assistant'");

        ArgumentNullException.ThrowIfNull(content);

        if (attachmentId == Guid.Empty)
            throw new ArgumentException("Attachment identifier cannot be empty");

        var normalizedContent = content.Trim();
        var hasAttachment = attachmentId.HasValue;

        if (role == "assistant" && string.IsNullOrWhiteSpace(normalizedContent))
            throw new ArgumentException("Assistant content cannot be empty");

        if (role == "assistant" && hasAttachment)
            throw new ArgumentException("Assistant messages cannot contain attachments");

        if (role == "user" && string.IsNullOrWhiteSpace(normalizedContent) && !hasAttachment)
            throw new ArgumentException("User content or attachment is required");

        var message = new Message
        {
            Id = Guid.NewGuid(),
            ConversationId = this.Id,
            Role = role,
            Content = normalizedContent,
            AttachmentId = attachmentId,
            CreatedAt = DateTime.UtcNow
        };

        this.Messages.Add(message);
        this.UpdatedAt = DateTime.UtcNow;

        return message;
    }

    /// <summary>
    /// Renomeia a conversa, validando que o novo título é válido
    /// </summary>
    /// <exception cref="ArgumentException">
    /// Lançada se newTitle for vazio/whitespace ou exceder o tamanho máximo.
    /// </exception>
    public void Rename(string newTitle)
    {
        // Validação de invariante dentro da entidade é a segunda linha de defesa. A primeira
        // linha (FluentValidation) já correu no ValidationFilter, mas
        // a entidade nunca deve confiar cegamente em quem a chama.
        if (string.IsNullOrWhiteSpace(newTitle))
            throw new ArgumentException("Title cannot be empty");

        // Limite arbitrário mas explícito — evita títulos absurdos
        // a rebentar a UI da sidebar (truncate CSS já existe, mas o
        // limite deve viver no domínio, não só no CSS).
        if (newTitle.Length > ConversationRules.MaxTitleLength)
            throw new ArgumentException($"Title cannot exceed {ConversationRules.MaxTitleLength} characters");

        this.Title = newTitle.Trim();

        // UpdatedAt já é usado pela sidebar para ordenar por
        // recência (moveToTop no frontend)
        this.UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Anexos carregados para esta conversa, incluindo os ainda não associados a mensagens.
    /// </summary>
    public ICollection<Attachment> Attachments { get; set; } = [];
}
