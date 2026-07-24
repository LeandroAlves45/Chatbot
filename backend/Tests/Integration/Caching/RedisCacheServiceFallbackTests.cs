using Infrastructure.Caching;
using Microsoft.Extensions.Logging.Abstractions;
using StackExchange.Redis;
using Testcontainers.Redis;
using Xunit;

namespace Tests.Integration.Caching;

/// <summary>
/// Cenário destrutivo isolado: este container é parado a meio do teste, por
/// isso não pode ser partilhado com RedisCacheServiceTests via IClassFixture
/// (contaminaria os testes de caminho feliz com uma ligação morta).
/// </summary>
[Trait("Category", "Docker")]
public class RedisCacheServiceFallbackTests : IAsyncLifetime
{
    private readonly RedisContainer _container = new RedisBuilder("redis:7.4.9-alpine")
        .Build();

    private IConnectionMultiplexer _connection = null!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        var options = ConfigurationOptions.Parse(_container.GetConnectionString());
        options.AbortOnConnectFail = false; // Permite que a ligação falhe sem lançar exceção
        options.ConnectRetry = 1; // Tenta reconectar apenas uma vez
        options.ConnectTimeout = 1000; // Timeout curto para testes rápidos
        options.AsyncTimeout = 1000; // Timeout curto para testes rápidos
        _connection = await ConnectionMultiplexer.ConnectAsync(options);
    }

    public async Task DisposeAsync()
    {
        await _connection.DisposeAsync();
        await _container.DisposeAsync();
    }

    [Fact]
    public async Task CatchOperations_WhenRedisIsStopped_FallbackWithoutThrowing()
    {
        // Arrange
        var cacheService = new RedisCacheService(_connection, NullLogger<RedisCacheService>.Instance);
        await _container.StopAsync(); // Simula falha do Redis

        // Act -> nenhuma das três operações pode lançar exceção, mesmo com Redis parado
        var getException = await Record.ExceptionAsync(() => cacheService.GetAsync<string>("test-key"));
        var setException = await Record.ExceptionAsync(
            () => cacheService.SetAsync("test-key", "value", TimeSpan.FromMinutes(5)));

        var removeException = await Record.ExceptionAsync(() => cacheService.RemoveAsync("test-key"));

        // Assert
        Assert.Null(getException);
        Assert.Null(setException);
        Assert.Null(removeException);

        var result = await cacheService.GetAsync<string>("test-key");
        Assert.Null(result); // Nenhum valor é retornado, mas sem exceção
    }

    [Fact]
    public async Task GetAsync_WhenCancellationRequested_ThrowsInsteadOfFallingBack()
    {
        // Arrange
        var cacheService = new RedisCacheService(_connection, NullLogger<RedisCacheService>.Instance);
        using var cts = new CancellationTokenSource();
        cts.Cancel(); // Cancela imediatamente

        // Act & Assert -> GetAsync deve respeitar o CancellationToken e lançar OperationCanceledException
        await Assert.ThrowsAsync<OperationCanceledException>(
            () => cacheService.GetAsync<string>("test-key", cts.Token));
    }

    [Fact]
    public async Task SetAsync_WhenCancellationRequested_ThrowsInsteadOfFallingBack()
    {
        var cacheService = new RedisCacheService(_connection, NullLogger<RedisCacheService>.Instance);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => cacheService.SetAsync(
                "test-key",
                "value",
                TimeSpan.FromMinutes(5),
                cts.Token));
    }

    [Fact]
    public async Task RemoveAsync_WhenCancellationRequested_ThrowsInsteadOfFallingBack()
    {
        var cacheService = new RedisCacheService(_connection, NullLogger<RedisCacheService>.Instance);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => cacheService.RemoveAsync("test-key", cts.Token));
    }
}
