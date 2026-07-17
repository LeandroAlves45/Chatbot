namespace WebApi.Health;

/// <summary>
/// Serviço que verifica o estado de saúde da aplicação, incluindo a ligação ao Redis e ao PostgreSQL.
/// </summary>
public enum CacheHealthStatus
{
    Connected,
    Unavailable,
    Disabled
}

/// <summary>
/// Estado técnico necessário para mapear o contrato HTTP de Health
/// </summary>
public record ApplicationHealthStatus(
    bool IsDatabaseConnected,
    CacheHealthStatus Cache
);

/// <summary>
/// Obtêm o estado das dependências técnicas da aplicação.
/// </summary>
public interface IHealthStatusService
{
    /// <summary>
    /// Obtêm o estado de saúde da aplicação, incluindo a ligação ao Redis e ao PostgreSQL.
    /// </summary>
    Task<ApplicationHealthStatus> GetHealthStatusAsync(CancellationToken cancellationToken = default);
}
