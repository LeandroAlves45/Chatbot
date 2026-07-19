using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using StackExchange.Redis;
using Infrastructure.Database;
using WebApi.Health;

namespace WebApi.Tests.Unit;

/// <summary>
/// Verifica a composição do estado técnico da aplicação a partir da conectividade da
/// base de dados e da presença ou estado opcional do Redis.
/// </summary>
public class HealthStatusServiceTests
{
    /// <summary>
    /// Cria um ChatbotDbContext InMemory isolado para os cenários em que a base deve estar
    /// disponível sem iniciar PostgreSQL.
    /// </summary>
    private static ChatbotDbContext CreateReachableInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<ChatbotDbContext>()
            .UseInMemoryDatabase(databaseName: $"ChatbotDb_Test_{Guid.NewGuid()}")
            .Options;

        var context = new ChatbotDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }

    private static ServiceProvider CreateServiceProvider(IConnectionMultiplexer? redisMultiplexer)
    {
        var services = new ServiceCollection();

        if (redisMultiplexer is not null)
        {
            services.AddSingleton<IConnectionMultiplexer>(redisMultiplexer);
        }

        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task GetHealthStatusAsync_WithReachableDatabaseAndNoRedis_ReturnsConnectedAndDisabled()
    {
        // Arrange
        using var dbContext = CreateReachableInMemoryDbContext();
        using var serviceProvider = CreateServiceProvider(redisMultiplexer: null);
        var healthStatusService = new HealthStatusService(dbContext, serviceProvider);

        // Act
        var result = await healthStatusService.GetHealthStatusAsync();

        // Assert
        Assert.True(result.IsDatabaseConnected);
        Assert.Equal(CacheHealthStatus.Disabled, result.Cache);
    }

    [Fact]
    public async Task GetHealthStatusAsync_WithReachableDatabaseAndConnectedRedis_ReturnsConnected()
    {
        // Arrange
        using var dbContext = CreateReachableInMemoryDbContext();
        var mockRedisMultiplexer = new Mock<IConnectionMultiplexer>();
        mockRedisMultiplexer.Setup(m => m.IsConnected).Returns(true);
        using var serviceProvider = CreateServiceProvider(mockRedisMultiplexer.Object);
        var healthStatusService = new HealthStatusService(dbContext, serviceProvider);

        // Act
        var result = await healthStatusService.GetHealthStatusAsync();

        // Assert
        Assert.True(result.IsDatabaseConnected);
        Assert.Equal(CacheHealthStatus.Connected, result.Cache);
    }

    [Fact]
    public async Task GetHealthStatusAsync_WithReachableDatabaseAndDisconnectedRedis_ReturnsUnavailable()
    {
        // Arrange
        using var dbContext = CreateReachableInMemoryDbContext();
        var mockRedisMultiplexer = new Mock<IConnectionMultiplexer>();
        mockRedisMultiplexer.Setup(m => m.IsConnected).Returns(false);
        using var serviceProvider = CreateServiceProvider(
            redisMultiplexer: mockRedisMultiplexer.Object);
        var healthStatusService = new HealthStatusService(dbContext, serviceProvider);

        // Act
        var result = await healthStatusService.GetHealthStatusAsync();

        // Assert
        Assert.True(result.IsDatabaseConnected);
        Assert.Equal(CacheHealthStatus.Unavailable, result.Cache);
    }

    [Fact]
    public async Task GetHealthStatusAsync_WithUnreachablePostgres_ReturnsDatabaseDisconnected()
    {
        // Arrange
        const string unreachableConnectionString =
            "Host=127.0.0.1;Port=1;Database=invalid_db;" +
            "Username=invalid_user;Password=invalid_password;Timeout=2";

        var options = new DbContextOptionsBuilder<ChatbotDbContext>()
            .UseNpgsql(unreachableConnectionString)
            .Options;

        using var dbContext = new ChatbotDbContext(options);
        using var serviceProvider = CreateServiceProvider(
            redisMultiplexer: null);
        var healthStatusService = new HealthStatusService(dbContext, serviceProvider);

        // Act
        var result = await healthStatusService.GetHealthStatusAsync();

        // Assert
        Assert.False(result.IsDatabaseConnected);
        Assert.Equal(CacheHealthStatus.Disabled, result.Cache);
    }
}
