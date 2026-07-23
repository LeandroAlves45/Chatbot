using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using Xunit;
using WebApi.Health;

namespace Tests.Integration.WebApi;

/// <summary>
/// Arranca a WebApi com configuração determinística e substitui apenas o probe técnico.
/// Assim, estes testes não dependem de nenhum serviço externo, nem do banco de dados real.
/// </summary>
public sealed class HealthWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly ApplicationHealthStatus _healthStatus;

    public HealthWebApplicationFactory(ApplicationHealthStatus healthStatus)
    {
        _healthStatus = healthStatus;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, config) =>
        {
            // Program exige DefaultConnection antes de construir o host. A ligação
            // não será usada porque IHealthStatusService é substituído abaixo.
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] =
                    "Host=localhost;Port=1;Database=health-tests;Username=x;Password=x;Timeout=1",
                ["ConnectionStrings:Redis"] = string.Empty,
                ["Authentication:SupabaseUrl"] = "https://test-project.supabase.co",
                ["Authentication:AllowedUserId"] = ConversationEndpointsFactory.AllowedSubject,
                ["Storage:SupabaseUrl"] = "https://test-project.supabase.co",
                ["Storage:SecretKey"] = "test-storage-secret",
                ["Storage:Bucket"] = "test-private-bucket"
            });
        });


        builder.ConfigureServices(services =>
        {
            // Substitui o probe técnico real por um mock controlado pelo teste.
            services.RemoveAll<IHealthStatusService>();
            var healthServiceMock = new Mock<IHealthStatusService>();
            healthServiceMock
                .Setup(service => service.GetHealthStatusAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(_healthStatus);

            services.AddSingleton<IHealthStatusService>(healthServiceMock.Object);
        });
    }
}

/// <summary>
/// Verifica o mapping HTTP real de /health para cada estado técnico possível.
/// </summary>
[Collection(WebApiIntegrationCollection.Name)]
public class HealthEndpointTests
{
    [Fact]
    public async Task Health_WithConnectedRedis_ReturnsHealthyWithCachedConnected()
    {
        // Arrange
        using var factory = new HealthWebApplicationFactory(
            new ApplicationHealthStatus(true, CacheHealthStatus.Connected)
        );
        using var client = factory.CreateClient(CreateClientOptions());

        // Act
        var response = await client.GetAsync("/health");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<HealthResponseBody>();
        Assert.Equal("healthy", body!.Status);
        Assert.Equal("connected", body.Cache);
    }

    [Fact]
    public async Task Health_WithDisconnectedRedis_ReturnsDegradedWithCacheUnavailable()
    {
        // Arrange
        using var factory = new HealthWebApplicationFactory(
            new ApplicationHealthStatus(true, CacheHealthStatus.Unavailable)
        );
        using var client = factory.CreateClient(CreateClientOptions());

        // Act
        var response = await client.GetAsync("/health");

        // Assert -> continua com 200, nunca 503, por causa só do cache (fallback gracioso)
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<HealthResponseBody>();
        Assert.Equal("degraded", body!.Status);
        Assert.Equal("unavailable", body.Cache);
    }

    [Fact]
    public async Task Health_WithoutRedisConfigured_ReturnsDegradedWithCacheDisabled()
    {
        // Arrange
        using var factory = new HealthWebApplicationFactory(
            new ApplicationHealthStatus(true, CacheHealthStatus.Disabled)
        );
        using var client = factory.CreateClient(CreateClientOptions());

        // Act
        var response = await client.GetAsync("/health");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<HealthResponseBody>();
        Assert.Equal("degraded", body!.Status);
        Assert.Equal("disabled", body.Cache);
    }

    [Theory]
    [InlineData(CacheHealthStatus.Connected)]
    [InlineData(CacheHealthStatus.Unavailable)]
    [InlineData(CacheHealthStatus.Disabled)]
    public async Task Health_WithUnreachableDatabase_Returns503RegardlessOfCacheStatus(
        CacheHealthStatus cacheStatus)
    {
        // Arrange -> o estado da base de dados domina o resultado HTTP,
        // independentemente do estado apresentado pelo cache.
        using var factory = new HealthWebApplicationFactory(
            new ApplicationHealthStatus(false, cacheStatus)
        );
        using var client = factory.CreateClient(CreateClientOptions());

        // Act
        var response = await client.GetAsync("/health");

        // Assert
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    /// <summary>
    /// Forma mínima do corpo JSON de /health necessária para os asserts acima.
    /// </summary>
    private sealed class HealthResponseBody
    {
        public string Status { get; set; } = null!;

        [JsonPropertyName("cache")]
        public string Cache { get; set; } = null!;
    }

    /// <summary>
    /// Mantém o pedido em HTTPS para testar diretamente o contrato do health endpoint.
    /// </summary>
    private static WebApplicationFactoryClientOptions CreateClientOptions()
    {
        return new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        };
    }
}
