using Domain.Constants;
using Domain.Interfaces;

namespace Infrastructure.ExternalServices;

/// <summary>
/// Validador tamanho declarado e assinatura binária antes do upload externo.
/// </summary>
public sealed class ImageContentValidator : IImageContentValidator
{
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] Gif87 = "GIF87a"u8.ToArray();
    private static readonly byte[] Gif89 = "GIF89a"u8.ToArray();
    private static readonly byte[] RifF = "RIFF"u8.ToArray();
    private static readonly byte[] Webp = "WEBP"u8.ToArray();

    public async Task<byte[]> ReadAndValidateAsync(
        Stream source,
        string contentType,
        long declaredSize,
        CancellationToken cancellationToken = default)
    {
        ImageAttachmentRules.Validate(contentType, declaredSize);

        await using var destination = new MemoryStream((int)declaredSize);
        var buffer = new byte[81920];
        long total = 0;

        while (true)
        {
            var read = await source.ReadAsync(buffer, cancellationToken);
            if (read == 0)
                break;

            total += read;
            if (total > ImageAttachmentRules.MaxSizeInBytes)
                throw new ArgumentException("Image file is too large");

            await destination.WriteAsync(
                buffer.AsMemory(0, read),
                cancellationToken);

        }

        if (total != declaredSize)
            throw new ArgumentException("Image size does not match declared size");

        var content = destination.ToArray();
        if (!HasExpectedSignature(content, contentType))
            throw new ArgumentException("Image content does not match declared content-type");

        return content;
    }

    private static bool HasExpectedSignature(
        ReadOnlySpan<byte> content,
        string contentType) =>
        contentType switch
        {
            "image/jpeg" => HasAt(content, 0, Jpeg),
            "image/png" => HasAt(content, 0, Png),
            "image/gif" => HasAt(content, 0, Gif87) || HasAt(content, 0, Gif89),
            "image/webp" => HasAt(content, 0, RifF) && HasAt(content, 8, Webp),
            _ => false
        };

    private static bool HasAt(
        ReadOnlySpan<byte> content,
        int offset,
        ReadOnlySpan<byte> signature) =>
        content.Length >= offset + signature.Length
        && content.Slice(offset, signature.Length).SequenceEqual(signature);
}
