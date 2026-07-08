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
}