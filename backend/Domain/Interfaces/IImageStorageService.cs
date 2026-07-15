namespace Domain.Interfaces;

/// <summary>
/// Contrato de armazenamento de imagens anexadas a mensagens.
/// Implementado em Infrastructure -> hoje em disco local, pode migrar
/// para blob storage num sprint futuro.
/// </summary>
public interface IImageStorageService
{
    /// <summary>
    /// Grava o conteúdo da imagem e devolve o URL relativa para servir via HTTP.
    /// no formato "/uploads/{conversationId}/{guid}.{extensao}".
    /// </summary>
    /// <exception cref="ArgumentException">
    /// Lançada se o content-type ou tamanho da imagem não forem válidos.
    /// </exception>
    Task<string> SaveAsync(
        Guid conversationId,
        Stream content,
        string contentType,
        long sizeInBytes,
        CancellationToken cancellationToken = default);
}
