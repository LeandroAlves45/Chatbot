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
    /// Adiciona uma mensagem a esta conversa, validando as regras mínimas de negócio
    /// </summary>
    /// <exception cref="ArgumentException">Lançada se role for inválido ou content vazio</exception>
    public Message AddMessage(string role, string content, string? imageUrl)
    {
        // Validação de invariante do domínio —> isto NUNCA deve acontecer
        // se o caller (use case) já validou com FluentValidation antes.
        // É uma segunda linha de defesa, não a primeira.
        if (role is not "user" && role is not "assistant")
        {
            throw new ArgumentException("Role must be either 'user' or 'assistant'");
        }

        if (string.IsNullOrWhiteSpace(content))
        {
            throw new ArgumentException("Content cannot be empty");
        }

        var message = new Message
        {
            Id = Guid.NewGuid(),
            ConversationId = this.Id,
            Role = role,
            Content = content,
            ImageUrl = imageUrl,
            CreatedAt = DateTime.UtcNow
        };

        this.Messages.Add(message);
        this.UpdatedAt = DateTime.UtcNow;

        return message;
    }
}