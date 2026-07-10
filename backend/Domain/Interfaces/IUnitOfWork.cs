namespace Domain.Interfaces;

/// <summary>
/// Persiste todas as alterações pendentes na DB
/// Usado neste file para poder ser usado em todos os repositórios
/// </summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Persiste todas as alterações pendentes na DB
    /// </summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}