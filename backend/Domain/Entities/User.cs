namespace Domain.Entities;

/// <summary>
/// Representa o utilizador do sistema.
/// No MVP existe apenas 1 registo seedado na BD.
/// </summary>
public class User
{
    /// <summary>
    /// Identificador único do utilizador.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Email do utilizador. (Único na BD)
    /// </summary>
    public required string Email { get; set; }

    /// <summary>
    /// Data de criação do utilizador.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Conversas pertencentes ao utilizador.
    /// </summary>
    public ICollection<Conversation> Conversations { get; set; } = [];
}