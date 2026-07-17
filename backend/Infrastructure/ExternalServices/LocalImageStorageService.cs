using Domain.Constants;
using Domain.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;

namespace Infrastructure.ExternalServices;

/// <summary>
/// Implementação de IImageStorageService que grava ficheiros no sistema
/// de ficheiros local, dentro de wwwroot/uploads, servidos como static files.
/// </summary>
public class LocalImageStorageService : IImageStorageService
{
    private const int MAX_HEADER_LENGTH = 12;
    private const int COPY_BUFFER_SIZE = 81920;

    private static readonly byte[] JPEG_SIGNATURE = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] PNG_SIGNATURE = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] GIF87A_SIGNATURE = "GIF87a"u8.ToArray();
    private static readonly byte[] GIF89A_SIGNATURE = "GIF89a"u8.ToArray();
    private static readonly byte[] RIFF_SIGNATURE = "RIFF"u8.ToArray();
    private static readonly byte[] WEBP_SIGNATURE = "WEBP"u8.ToArray();

    // IWebHostEnvironment.WebRootPath dá o caminho absoluto de wwwroot/ de
    // forma portável entre ambientes (dev/produção), em vez de assumir um caminho fixo.
    private readonly IWebHostEnvironment _webHostEnvironment;
    private readonly ILogger<LocalImageStorageService> _logger;

    /// <summary>
    /// Injeta o ambiente de hosting via DI, usado para localizar wwwroot/.
    /// </summary>
    public LocalImageStorageService(
        IWebHostEnvironment webHostEnvironment,
        ILogger<LocalImageStorageService> logger)
    {
        _webHostEnvironment = webHostEnvironment;
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task<string> SaveAsync(
        Guid conversationId,
        Stream content,
        string contentType,
        long sizeInBytes,
        CancellationToken cancellationToken = default)
    {
        // Nunca confiar no frontend -> revalida aqui mesmo que validação já tenha corrido no endpoint.
        ImageAttachmentRules.Validate(contentType, sizeInBytes);

        var webRootPath = string.IsNullOrWhiteSpace(_webHostEnvironment.WebRootPath)
            ? Path.Combine(_webHostEnvironment.ContentRootPath, "wwwroot")
            : _webHostEnvironment.WebRootPath;

        var uploadsFolder = Path.Combine(
            webRootPath,
            "uploads",
            conversationId.ToString()
        );

        // Cria o diretório se não existir, para evitar erros de IO.
        Directory.CreateDirectory(uploadsFolder);

        var fileId = Guid.NewGuid();
        var temporaryPath = Path.Combine(uploadsFolder, $"{fileId}.upload");

        try
        {
            var actualSize = await CopyWithLimitAsync(
                content,
                temporaryPath,
                ImageAttachmentRules.MaxSizeInBytes,
                cancellationToken
            );

            if (actualSize != sizeInBytes)
                throw new ArgumentException("Image size does not match declared size");

            var hasValidSignature = await HasExpectedSignatureAsync(
                temporaryPath,
                contentType,
                cancellationToken
            );

            if (!hasValidSignature)
                throw new ArgumentException(
                    "Image content does not match declared content-type");

            var extension = MapContentTypeToExtension(contentType);
            var fileName = $"{fileId}.{extension}";
            var finalPath = Path.Combine(uploadsFolder, fileName);

            // Move o ficheiro temporário para o local final.
            File.Move(temporaryPath, finalPath);

            return $"/uploads/{conversationId}/{fileName}";
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    /// <inheritdoc/>
    public Task DeleteConversationImagesAsync(
        Guid conversationId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var uploadsRoot = GetUploadsRootPath();

        var targetFolder = Path.GetFullPath(
            Path.Combine(uploadsRoot, conversationId.ToString()));

        var rootPrefix = uploadsRoot + Path.DirectorySeparatorChar;

        var comparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

        if (!targetFolder.StartsWith(rootPrefix, comparison))
            throw new InvalidOperationException(
                "Resolved conversation upload path is outside the uploads root directory");

        try
        {
            if (Directory.Exists(targetFolder))
                Directory.Delete(targetFolder, recursive: true);
        }
        catch (IOException ex)
        {
            _logger.LogWarning(
                ex,
                "Could not delete images for conversation {ConversationId}",
                conversationId);
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogWarning(
                ex,
                "Could not delete images for conversation {ConversationId}",
                conversationId);
        }
        return Task.CompletedTask;
    }

    /// <summary>
    /// Converte um content-type MIME para a extensão de ficheiro correspondente.
    /// Garante que a extensão é sempre válida e segura.
    /// </summary>
    private static string MapContentTypeToExtension(string contentType)
    {
        return contentType switch
        {
            "image/png" => "png",
            "image/jpeg" => "jpg",
            "image/gif" => "gif",
            "image/webp" => "webp",
            // Nunca deveria chegar aqui pois ImageAttachmentRules.Validate já valida o content-type.
            _ => throw new ArgumentException($"Unsupported content type: {contentType}")
        };
    }

    /// <summary>
    /// Validação das assinaturas binárias de um ficheiro.
    /// </summary>
    private static async Task<bool> HasExpectedSignatureAsync(
        string filePath,
        string contentType,
        CancellationToken cancellationToken)
    {
        await using var fileStream = new FileStream(
            filePath,
            new FileStreamOptions
            {
                Mode = FileMode.Open,
                Access = FileAccess.Read,
                Share = FileShare.Read,
                Options = FileOptions.Asynchronous | FileOptions.SequentialScan
            }
        );

        var header = new byte[MAX_HEADER_LENGTH];
        var bytesRead = 0;

        while (bytesRead < header.Length)
        {
            var read = await fileStream.ReadAsync(
                header.AsMemory(bytesRead, header.Length - bytesRead),
                cancellationToken
            );

            if (read == 0)
            {
                break;
            }

            bytesRead += read;
        }

        return contentType switch
        {
            "image/jpeg" => HasSignatureAt(header, bytesRead, 0, JPEG_SIGNATURE),
            "image/png" => HasSignatureAt(header, bytesRead, 0, PNG_SIGNATURE),
            "image/gif" =>
                HasSignatureAt(header, bytesRead, 0, GIF87A_SIGNATURE)
                || HasSignatureAt(header, bytesRead, 0, GIF89A_SIGNATURE),
            "image/webp" =>
                HasSignatureAt(header, bytesRead, 0, RIFF_SIGNATURE)
                && HasSignatureAt(header, bytesRead, 8, WEBP_SIGNATURE),
            _ => false
        };
    }

    /// <summary>
    /// Copia o conteúdo sem permitir que o tamanho real ultrapasse o limite.
    /// </summary>
    private static async Task<long> CopyWithLimitAsync(
        Stream source,
        string destinationPath,
        long maximumSize,
        CancellationToken cancellationToken)
    {
        await using var destination = new FileStream(
            destinationPath,
            new FileStreamOptions
            {
                Mode = FileMode.CreateNew,
                Access = FileAccess.Write,
                Share = FileShare.None,
                BufferSize = COPY_BUFFER_SIZE,
                Options = FileOptions.Asynchronous | FileOptions.SequentialScan
            }
        );

        var buffer = new byte[COPY_BUFFER_SIZE];
        long totalBytes = 0;

        while (true)
        {
            var bytesRead = await source.ReadAsync(buffer, cancellationToken);
            if (bytesRead == 0)
            {
                break;
            }

            totalBytes += bytesRead;

            if (totalBytes > maximumSize)
            {
                throw new ArgumentException("Image file is too large");
            }

            await destination.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
        }

        return totalBytes;
    }

    private static bool HasSignatureAt(
        byte[] header,
        int bytesRead,
        int offset,
        byte[] signature)
    {
        return bytesRead >= offset + signature.Length
            && header.AsSpan(offset, signature.Length).SequenceEqual(signature);
    }

    private string ResolveWebRootPath()
    {
        return string.IsNullOrWhiteSpace(_webHostEnvironment.WebRootPath)
            ? Path.Combine(_webHostEnvironment.ContentRootPath, "wwwroot")
            : _webHostEnvironment.WebRootPath;
    }

    private string GetUploadsRootPath()
    {
        return Path.GetFullPath(Path.Combine(ResolveWebRootPath(), "uploads"));
    }
}
