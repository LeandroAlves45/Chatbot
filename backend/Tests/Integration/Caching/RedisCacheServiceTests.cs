using Application.Abstractions;
using Infrastructure.Caching;
using Microsoft.Extensions.Logging.Abstractions;
using StackExchange.Redis;
using Xunit;

namespace Tests.Integration.Caching;

/// <summary>
/// Testes de round-trip, TTL, remoção e JSON corrompido contra um Redis real.
/// Usa IClassFixture -> um único container para toda a classe.
/// </summary>
[Trait("Category", "Docker")]
public class RedisCacheServiceTests : IClassFixture<RedisContainerFixture>
{
    private readonly RedisCacheService _cacheService;
    private readonly IConnectionMultiplexer _connection;

    public RedisCacheServiceTests(RedisContainerFixture fixture)
    {
        _connection = fixture.Connection;
        _cacheService = new RedisCacheService(_connection, NullLogger<RedisCacheService>.Instance);
    }

    private sealed record SampleDto(string Name, int Value);

    [Fact]
    public async Task SetAsync_ThenGetAsync_ReturnsSameValue()
    {
        // Arrange
        var key = $"test:{Guid.NewGuid()}";
        var original = new SampleDto("Test Conversation", 42);

        // Act
        await _cacheService.SetAsync(key, original, TimeSpan.FromSeconds(5));
        var retrieved = await _cacheService.GetAsync<SampleDto>(key);

        // Assert -> ida e volta real do JSON, não um mock
        Assert.Equal(original, retrieved);
    }

    [Fact]
    public async Task GetAsync_WithNonExistentKey_ReturnsNull()
    {
        // Arrange
        var key = $"test:{Guid.NewGuid()}";

        // Act
        var retrieved = await _cacheService.GetAsync<SampleDto>(key);

        // Assert
        Assert.Null(retrieved);
    }

    [Fact]
    public async Task SetAsync_WithShortTTL_ExpiresWithoutExplicitRemove()
    {
        // Arrange
        var key = $"test:{Guid.NewGuid()}";
        await _cacheService.SetAsync(key, "value", TimeSpan.FromSeconds(1));

        // Confirma que a entrada chegou a existir. Sem este assert, uma regressão
        // que transformasse SetAsync em no-op também faria o teste terminar verde.
        Assert.Equal("value", await _cacheService.GetAsync<string>(key));

        // Act -> polling com deadline, evita "sleep fixo" instável sob carga
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(5);
        string? retrieved;
        do
        {
            retrieved = await _cacheService.GetAsync<string>(key);
            if (retrieved is null) break;
            await Task.Delay(50); // 50ms polling
        } while (DateTime.UtcNow < deadline);

        // Assert
        Assert.Null(retrieved);
    }

    [Fact]
    public async Task RemoveAsync_DeletesExistingEntry()
    {
        // Arrange
        var key = $"test:{Guid.NewGuid()}";
        await _cacheService.SetAsync(key, "value", TimeSpan.FromSeconds(5));

        Assert.Equal("value", await _cacheService.GetAsync<string>(key));

        // Act
        await _cacheService.RemoveAsync(key);
        var retrieved = await _cacheService.GetAsync<string>(key);

        // Assert
        Assert.Null(retrieved);
    }

    [Fact]
    public async Task GetAsync_WithCorruptedJson_ReturnsNullAndDeleteEntry()
    {
        // Arrange -> escreve um valor Redis diretamente, sem passar por SetAsync,
        // para simular uma entrada de uma versão anterior do DTO
        var key = $"test:{Guid.NewGuid()}";
        var database = _connection.GetDatabase();
        await database.StringSetAsync(key, "{ this is not a valid JSON for SampleDto }");

        // Act
        var retrieved = await _cacheService.GetAsync<SampleDto>(key);

        // Assert -> trata como miss, não lança JsonException
        Assert.Null(retrieved);

        // Assert -> RedisCacheService também limpa a entrada corrompida (evita repetir o aviso)
        var stillExists = await database.KeyExistsAsync(key);
        Assert.False(stillExists);
    }
}
