namespace Domain.Interfaces;

/// <summary>
/// Lê e valida um ficheiro de imagem sem expor detalhes do transporte HTTP.
/// </summary>
public interface IImageContentValidator
{
    /// <summary>
    /// Confirma tamanho, tipo declarado e assinatura binária antes da persistência.
    /// </summary>
    Task<byte[]> ReadAndValidateAsync(
        Stream source,
        string contentType,
        long declaredSize,
        CancellationToken cancellationToken = default);
}
