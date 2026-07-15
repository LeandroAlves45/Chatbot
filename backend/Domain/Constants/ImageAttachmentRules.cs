namespace Domain.Constants;

/// <summary>
/// Regras de negócio para anexos de imagem em mensagens.
/// Centraliza os limites usados tanto na validação (Application/Infrastructure)
/// como, potencialmente, numa mensagem de erro amigável ao utilizador.
/// </summary>
public static class ImageAttachmentRules
{
    /// <summary>
    /// Lista fechada e explícita, não "qualquer imagem" — reduz superfície
    /// de ataque (nunca aceitar SVG, por exemplo, que pode conter script
    /// embutido) e mantém-se alinhado com o que a Claude API aceita como
    /// content block de imagem.
    /// </summary>
    public static readonly string[] AllowedContentTypes = [
        "image/png",
        "image/jpeg",
        "image/gif",
        "image/webp",
    ];

    /// <summary>
    /// 5 MB é um limite prático para uma app pessoal, grande o suficiente
    /// para fotos de telemóvel comprimidas, pequeno o suficiente para não
    /// gerar uploads lentos ou pressão no disco local.
    /// </summary>
    public static readonly long MaxSizeInBytes = 5 * 1024 * 1024;

    /// <summary>
    /// Valida os metadados declarados para um anexo de imagem.
    /// A assinatura binária é validada na fronteira de Infrastructure.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// Lançada se o content-type não estiver na lista permitida, ou o tamanho
    /// for inválido.
    /// </exception>
    public static void Validate(string contentType, long sizeInBytes)
    {
        if (!AllowedContentTypes.Contains(contentType))
        {
            throw new ArgumentException("Image type is not supported");
        }

        if (sizeInBytes <= 0)
            throw new ArgumentException("Image file is empty");

        if (sizeInBytes > MaxSizeInBytes)
            throw new ArgumentException("Image file is too large");
    }
}
