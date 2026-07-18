using System.Text;

using Infrastructure.ExternalServices;

using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace Tests.Integration.ExternalServices;

/// <summary>
/// Verifica a integração do armazenamento local com um diretório real temporário.
/// </summary>
public class LocalImageStorageServiceTests
{
    /// <summary>
    /// Cria um caminho temporário exclusivo para impedir interferência entre testes.
    /// </summary>
    private static string CreateTemporaryWebRootPath()
    {
        var webRoot = Path.Combine(
            Path.GetTempPath(),
            "chatbot-tests",
            Guid.NewGuid().ToString()
        );

        Directory.CreateDirectory(webRoot);
        return webRoot;
    }

    /// <summary>
    /// Cria o serviço de web root controlado pelo teste.
    /// </summary>
    private static LocalImageStorageService CreateService(string webRoot)
    {
        var environment = new Mock<IWebHostEnvironment>();
        environment
            .SetupGet(value => value.WebRootPath)
            .Returns(webRoot);

        // Segundo parâmetro do construtor. NullLogger evita configurar
        // um sink real de logging só para os testes passarem a compilar.
        return new LocalImageStorageService(environment.Object, NullLogger<LocalImageStorageService>.Instance);
    }

    [Fact]
    public async Task SaveAsync_WithValidImage_WritesFileAndReturnsRelativeUrl()
    {
        // Arrange
        var webRoot = CreateTemporaryWebRootPath();

        try
        {
            var service = CreateService(webRoot);
            var conversationId = Guid.NewGuid();
            var bytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xD9 };
            var content = new MemoryStream(bytes);

            // Act
            var relativeUrl = await service.SaveAsync(
                conversationId,
                content,
                "image/jpeg",
                bytes.Length,
                CancellationToken.None
            );

            var relativePath = relativeUrl
                .TrimStart('/')
                .Replace('/', Path.DirectorySeparatorChar);

            var savedPath = Path.Combine(webRoot, relativePath);

            // Assert
            Assert.Equal(
                (true, true, ".jpg"),
                (
                    relativeUrl.StartsWith($"/uploads/{conversationId}"),
                    File.Exists(savedPath),
                    Path.GetExtension(savedPath)
                )
            );
        }
        finally
        {
            // Apaga o diretório temporário
            Directory.Delete(webRoot, recursive: true);
        }
    }

    [Fact]
    public async Task SaveAsync_WithInvaliContentType_ThrowsArgumentException()
    {
        // Arrange
        var webRoot = CreateTemporaryWebRootPath();

        try
        {
            var service = CreateService(webRoot);
            var content = new MemoryStream(new byte[] { 1, 2, 3 });

            // Act & Assert
            await Assert.ThrowsAsync<ArgumentException>(
                () => service.SaveAsync(
                    Guid.NewGuid(),
                    content,
                    "image/svg+xml",
                    content.Length,
                    CancellationToken.None
                )
            );
        }
        finally
        {
            // Apaga o diretório temporário
            Directory.Delete(webRoot, recursive: true);
        }
    }

    [Fact]
    public async Task SaveAsync_WithSpoofedContentType_ThrowsArgumentException()
    {
        // Arrange
        var webRoot = CreateTemporaryWebRootPath();

        try
        {
            var service = CreateService(webRoot);

            // O payload começa por texto SVG, mas o caller tenta apresentar como JPEG
            var spoofedBytes = Encoding.UTF8.GetBytes(
                "<svg xmlns=\"http://www.w3.org/2000/svg\"></svg>"
            );
            var content = new MemoryStream(spoofedBytes);

            // Act & Assert
            await Assert.ThrowsAsync<ArgumentException>(
                () => service.SaveAsync(
                    Guid.NewGuid(),
                    content,
                    "image/jpeg",
                    content.Length,
                    CancellationToken.None
                )
            );
        }
        finally
        {
            // Apaga o diretório temporário
            Directory.Delete(webRoot, recursive: true);
        }
    }

    // ─────────────────────────────────────────────
    // DeleteConversationImagesAsync
    // ─────────────────────────────────────────────

    [Fact]
    public async Task DeleteConversationImagesAsync_WithExistingFolder_RemovesFolderAndContents()
    {
        // Arrange
        var webRoot = CreateTemporaryWebRootPath();

        try
        {
            var service = CreateService(webRoot);
            var conversationId = Guid.NewGuid();
            var conversationFolder = Path.Combine(webRoot, "uploads", conversationId.ToString());
            Directory.CreateDirectory(conversationFolder);

            // Cria um arquivo de teste dentro da pasta
            await File.WriteAllBytesAsync(Path.Combine(conversationFolder, "photo.jpg"), [0xFF, 0xD8, 0xFF, 0xD9]);

            // Act
            await service.DeleteConversationImagesAsync(conversationId, CancellationToken.None);

            // Assert
            Assert.False(Directory.Exists(conversationFolder));
        }
        finally
        {
            // Apaga o diretório temporário
            Directory.Delete(webRoot, recursive: true);
        }
    }

    [Fact]
    public async Task DeleteConversationImagesAsync_WithNonExistingFolder_CompletesWithoutThrowing()
    {
        // Arrange
        var webRoot = CreateTemporaryWebRootPath();

        try
        {
            var service = CreateService(webRoot);
            var conversationId = Guid.NewGuid();

            // Act & Assert -> a ausência do diretório é sucesso idempotente,
            // nunca deve lançar.
            await service.DeleteConversationImagesAsync(conversationId, CancellationToken.None);
        }
        finally
        {
            // Apaga o diretório temporário
            Directory.Delete(webRoot, recursive: true);
        }
    }

    [Fact]
    public async Task DeleteConversationImagesAsync_CalledTwice_IsIdempotent()
    {
        // Arrange
        var webRoot = CreateTemporaryWebRootPath();

        try
        {
            var service = CreateService(webRoot);
            var conversationId = Guid.NewGuid();
            var conversationFolder = Path.Combine(webRoot, "uploads", conversationId.ToString());
            Directory.CreateDirectory(conversationFolder);

            // Act -> Chama duas vezes, a segunda deve ser idempotente
            await service.DeleteConversationImagesAsync(conversationId, CancellationToken.None);
            await service.DeleteConversationImagesAsync(conversationId, CancellationToken.None);

            // Assert
            Assert.False(Directory.Exists(conversationFolder));
        }
        finally
        {
            // Apaga o diretório temporário
            Directory.Delete(webRoot, recursive: true);
        }
    }
}
