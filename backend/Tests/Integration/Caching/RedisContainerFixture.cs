using StackExchange.Redis;
using Testcontainers.Redis;
using Xunit;

namespace Tests.Integration.Caching;

/// <summary>
/// Partilha um único container Redis saudável entre todos os testes de
/// RedisCacheServiceTests. xUnit cria esta fixture uma vez por classe que a
/// referencia via IClassFixture, não uma vez por [Fact].
/// </summary>
public sealed class RedisContainerFixture : IAsyncLifetime
{
    private readonly RedisContainer _container = new RedisBuilder("redis:7.4.9-alpine")
        .Build();

    public IConnectionMultiplexer Connection { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        Connection = await ConnectionMultiplexer.ConnectAsync(_container.GetConnectionString());
    }

    public async Task DisposeAsync()
    {
        await Connection.DisposeAsync();
        await _container.DisposeAsync();
    }
}
