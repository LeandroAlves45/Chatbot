using Domain.Constants;
using Infrastructure.ExternalServices;

namespace Tests.Unit.Infrastructure;

/// <summary>
/// Valida bytes reais, não apenas content type e tamanho declarados pelo cliente.
/// </summary>
public sealed class ImageContentValidatorTests
{
    private readonly ImageContentValidator _subject = new();

    [Theory]
    [MemberData(nameof(ValidImages))]
    public async Task ReadAndValidateAsync_WithSupportedSignature_ReturnsOriginalBytes(
        string contentType,
        byte[] bytes
    )
    {
        // Act
        await using var source = new MemoryStream(bytes);

        var result = await _subject.ReadAndValidateAsync(
            source,
            contentType,
            bytes.Length
        );

        // Assert
        Assert.Equal(bytes, result);
    }

    [Theory]
    [InlineData("image/png")]
    [InlineData("image/jpeg")]
    [InlineData("image/gif")]
    [InlineData("image/webp")]
    public async Task ReadAndValidateAsync_WithMismatchedSignature_ThrowsArgumentException(
        string contentType
    )
    {
        // Arrange
        var bytes = "not-an-image"u8.ToArray();
        await using var source = new MemoryStream(bytes);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _subject.ReadAndValidateAsync(source, contentType, bytes.Length)
        );

        Assert.Equal("Image content does not match declared content-type", exception.Message);
    }

    [Fact]
    public async Task ReadAndValidateAsync_WhenDeclaredSizeDiffersFromStream_ThrowsArgumentException()
    {
        // Arrange
        var bytes = CreatePng();
        await using var source = new MemoryStream(bytes);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _subject.ReadAndValidateAsync(source, "image/png", bytes.Length + 1)
        );

        Assert.Equal("Image size does not match declared size", exception.Message);
    }

    [Fact]
    public async Task ReadAndValidateAsync_WhenRealStreamExceedsLimit_ThrowsArgumentException()
    {
        // Arrange
        var bytes = new byte[ImageAttachmentRules.MaxSizeInBytes + 1];
        CreatePng().CopyTo(bytes, 0);
        await using var source = new MemoryStream(bytes);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _subject.ReadAndValidateAsync(
                source,
                "image/png",
                ImageAttachmentRules.MaxSizeInBytes
            )
        );

        Assert.Equal("Image file is too large", exception.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task ReadAndValidateAsync_WhenDeclaredSizeIsNotPositive_ThrowsArgumentException(
        long declaredSize
    )
    {
        // Act & Assert
        await using var source = new MemoryStream();

        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _subject.ReadAndValidateAsync(source, "image/png", declaredSize)
        );

        Assert.Equal("Image file is empty", exception.Message);
    }

    [Fact]
    public async Task ReadAndValidateAsync_WithUnsupportedContentType_ThrowsArgumentException()
    {
        // Arrange
        var bytes = CreatePng();
        await using var source = new MemoryStream(bytes);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _subject.ReadAndValidateAsync(source, "image/svg+xml", bytes.Length)
        );

        Assert.Equal("Image type is not supported", exception.Message);
    }

    [Fact]
    public async Task ReadAndValidateAsync_WhenCancelled_PropagatesCancellation()
    {
        // Arrange
        var bytes = CreatePng();
        await using var source = new MemoryStream(bytes);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _subject.ReadAndValidateAsync(
                source,
                "image/png",
                bytes.Length,
                cts.Token
            )
        );
    }

    public static TheoryData<string, byte[]> ValidImages => new()
    {
        { "image/jpeg", new byte[] { 0xFF, 0xD8, 0xFF, 0xD9 } },
        { "image/png", CreatePng() },
        { "image/gif", "GIF87a"u8.ToArray() },
        { "image/gif", "GIF89a"u8.ToArray() },
        { "image/webp", CreateWebp() }
    };

    private static byte[] CreatePng() =>
        [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private static byte[] CreateWebp() =>
        [0x52, 0x49, 0x46, 0x46, 0, 0, 0, 0, 0x57, 0x45, 0x42, 0x50];
}

