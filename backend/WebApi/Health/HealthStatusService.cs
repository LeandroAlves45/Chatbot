using Infrastructure.Database;
using WebApi.Health;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace WebApi.Health;

/// <summary>
/// Consulta o PostgreSQL e observa o multiplexer opcional sem executar regras de negócio.
/// </summary>
public class HealthStatusService : IHealthStatusService
{
    private readonly ChatbotDbContext _dbContext;
    private readonly IServiceProvider _serviceProvider;

    public HealthStatusService(ChatbotDbContext dbContext, IServiceProvider serviceProvider)
    {
        _dbContext = dbContext;
        _serviceProvider = serviceProvider;
    }

    public async Task<ApplicationHealthStatus> GetHealthStatusAsync(CancellationToken cancellationToken = default)
    {
        // Verifica a ligação ao PostgreSQL
        var isDatabaseConnected = await _dbContext.Database.CanConnectAsync(cancellationToken);

        // Verifica a ligação ao Redis, se estiver configurado
        var redisHealthStatus = _serviceProvider.GetService<IConnectionMultiplexer>();

        var cacheHealthStatus = redisHealthStatus is null
            ? CacheHealthStatus.Disabled
            : redisHealthStatus.IsConnected
                ? CacheHealthStatus.Connected
                : CacheHealthStatus.Unavailable;

        return new ApplicationHealthStatus(
            IsDatabaseConnected: isDatabaseConnected,
            Cache: cacheHealthStatus
        );
    }
}
