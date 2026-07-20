using System.Net;
using Application.DTOs;
using Domain.Constants;
using Microsoft.AspNetCore.Mvc.Testing;
using Moq;
using WebApi.Health;

namespace Tests.Integration.WebApi;

/// <summary>
/// Verifica a fronteira de autorização da API com a policy real e identidades controladas.
/// </summary>
[Collection(WebApiIntegrationCollection.Name)]
public sealed class AuthenticationTests
{
    [Fact]
    public async Task Conversations_WithoutAuthenticatedUser_ReturnsUnauthorized()
    {
        // Arrange
        using var factory = new ConversationEndpointsFactory(authenticatedSubject: null);
        using var client = factory.CreateClient(CreateClientOptions());

        var response = await client.GetAsync("/api/conversations");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Conversations_WithDifferentSubject_ReturnsForbidden()
    {
        // Arrange
        const string differentSubject = "22222222-2222-2222-2222-222222222222";
        using var factory = new ConversationEndpointsFactory(differentSubject);
        using var client = factory.CreateClient(CreateClientOptions());

        var response = await client.GetAsync("/api/conversations");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Conversations_WithAllowedSubject_ReturnsOk()
    {
        // Arrange
        using var factory = new ConversationEndpointsFactory();
        SetupRepositoryForConversationsList(factory);
        using var client = factory.CreateClient(CreateClientOptions());

        var response = await client.GetAsync("/api/conversations");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Health_WithoutAuthenticatedUser_DoesNotReturnUnauthorized()
    {
        // Arrange
        using var factory = new HealthWebApplicationFactory(
            new ApplicationHealthStatus(true, CacheHealthStatus.Connected));
        using var client = factory.CreateClient(CreateClientOptions());

        var response = await client.GetAsync("/health");

        Assert.NotEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    /// <summary>
    /// Evita redirects HTTPS no servidor em memória para observar o status real.
    /// </summary>
    private static WebApplicationFactoryClientOptions CreateClientOptions()
    {
        return new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        };
    }

    /// <summary>
    /// Configura o caminho de sucesso sem transformar o teste de autorização num teste de
    /// persistência ou cache.
    /// </summary>
    private static void SetupRepositoryForConversationsList(ConversationEndpointsFactory factory)
    {
        factory.CacheService
            .Setup(cache => cache.GetAsync<IReadOnlyList<ConversationResponse>>(
                It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<ConversationResponse>?)null);
        factory.Repository
            .Setup(repo => repo.GetAllByUserIdAsync(
                DefaultUser.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
    }
}

