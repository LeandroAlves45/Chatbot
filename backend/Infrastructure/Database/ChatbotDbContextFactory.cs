using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace Infrastructure.Database;

/// <summary>
/// Permite ao dotnet-ef criar migrations sem correr a WebAPI.
/// </summary>

public class ChatbotDbContextFactory : IDesignTimeDbContextFactory<ChatbotDbContext>
{
    public ChatbotDbContext CreateDbContext(string[] args)
    {
        // UserSecretsId copiado de backend/WebApi/WebApi.csproj (<UserSecretsId>...)
        // Passado como string, não como tipo genérico, para o Infrastructure
        // não precisar de referenciar o WebApi (respeita Clean Architecture:
        // dependências apontam para dentro, nunca para fora)
        const string webApiUserSecretsId = "0ef7bcca-373e-415c-9e83-df8fa379f4ee";

        var configuration = new ConfigurationBuilder()
            .AddUserSecrets(webApiUserSecretsId)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Connection string 'DefaultConnection' not found in User Secrets neither in environment variables." +
                "Necessary for dotnet-ef to create/apply migrations.");

        var optionsBuilder = new DbContextOptionsBuilder<ChatbotDbContext>();
        optionsBuilder.UseNpgsql(connectionString);
        return new ChatbotDbContext(optionsBuilder.Options);
    }
}