using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace Infrastructure.Database;

/// <summary>
/// Cria o DbContext usado pelas ferramentas EF sem arrancar a WebApi.
/// </summary>
public sealed class ChatbotDbContextFactory : IDesignTimeDbContextFactory<ChatbotDbContext>
{
    public ChatbotDbContext CreateDbContext(string[] args)
    {
        // O identificador evita uma referência de Infrastructure para WebApi apenas
        // para aceder à configuração de design time.
        const string webApiUserSecretsId = "0ef7bcca-373e-415c-9e83-df8fa379f4ee";

        var configuration = new ConfigurationBuilder()
            .AddUserSecrets(webApiUserSecretsId)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                "Connection string 'DefaultConnection' is required for EF Core tooling."
            );

        var optionsBuilder = new DbContextOptionsBuilder<ChatbotDbContext>();
        optionsBuilder.UseNpgsql(connectionString);
        return new ChatbotDbContext(optionsBuilder.Options);
    }
}
