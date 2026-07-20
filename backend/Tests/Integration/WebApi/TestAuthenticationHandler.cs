using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Tests.Integration.WebApi;

/// <summary>
/// Configuração controlada pelos testes para simular um utilizador autenticado.
/// Um subject nulo representa um pedido anónimo.
/// </summary>
public sealed class TestAuthenticationOptions : AuthenticationSchemeOptions
{
    /// <summary>
    /// Valor do claim JWT "sub" (subject) que será apresentado á policy real.
    /// </summary>
    public string? Subject { get; set; }
}

/// <summary>
/// Autentica pedidos de integracão sem depender do Supabase ou de criptografia JWT.
/// A autorização continua a ser avaliada pela policy real da aplicação.
/// </summary>
public sealed class TestAuthenticationHandler : AuthenticationHandler<TestAuthenticationOptions>
{
    /// <summary>
    /// Nome estável do scheme usado apenas pelo host de testes.
    /// </summary>
    /// <remarks>
    /// Chamado "SchemeName" e não "Scheme" porque <see cref="AuthenticationHandler{TOptions}"/>
    /// já expõe uma propriedade de instância "Scheme"; reutilizar o nome escondia esse membro.
    /// </remarks>
    public const string SchemeName = "TestAuthentication";

    /// <summary>
    /// Inicializa o handler com os serviços exigidos pelo pipeline de autenticação.
    /// </summary>
    public TestAuthenticationHandler(
        IOptionsMonitor<TestAuthenticationOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    /// <summary>
    /// Cria uma identidade com o subject configurado ou deixa o pedido anónimo.
    /// </summary>
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (string.IsNullOrEmpty(Options.Subject))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var claims = new[]
        {
            new Claim("sub", Options.Subject),
        };

        var identity = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, SchemeName);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
