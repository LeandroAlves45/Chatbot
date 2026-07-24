using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace Tests.Integration.WebApi;

[Collection(WebApiIntegrationCollection.Name)]
public sealed class StorageOptionsStartupTests
{
    [Fact]
    public void CreateClient_WithInvalidStorageOptions_ThrowsOptionsValidationException()
    {
        // Arrange
        using var factory = new InvalidStorageFactory();

        // Act & Assert
        Assert.Throws<OptionsValidationException>(() => factory.CreateClient());
    }

    private sealed class InvalidStorageFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureAppConfiguration((_, configuration) =>
            {
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] =
                                "Host=127.0.0.1;Database=unused;Username=test;Password=test",
                    ["ConnectionStrings:Redis"] = string.Empty,
                    ["ANTHROPIC_API_KEY"] = "test-key",
                    ["Authentication:SupabaseUrl"] = "https://test.supabase.co",
                    ["Authentication:AllowedUserId"] =
                                "11111111-1111-1111-1111-111111111111",
                    ["Storage:SupabaseUrl"] = "not-an-https-url",
                    ["Storage:SecretKey"] = string.Empty,
                    ["Storage:Bucket"] = string.Empty
                });
            });
        }
    }
}

