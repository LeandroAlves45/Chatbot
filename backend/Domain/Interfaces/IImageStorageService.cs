namespace Domain.Interfaces;

/// <summary>
/// Fronteira de acesso ao bucket privado. Não produz URLs públicos.
/// </summary>
public interface IImageStorageService
{
    Task SaveAsync(
        string storagePath,
        ReadOnlyMemory<byte> content,
        string contentType,
        CancellationToken cancellationToken = default);

    Task<StoredImageContent?> DownloadAsync(
        string storagePath,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        string storagePath,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Conteúdo validado lido do bucket privado.
/// </summary>
public sealed record StoredImageContent(
    ReadOnlyMemory<byte> Content,
    string ContentType);
