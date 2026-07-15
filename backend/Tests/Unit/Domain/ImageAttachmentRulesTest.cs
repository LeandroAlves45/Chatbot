using Xunit;
using Domain.Constants;

namespace Tests.Unit.Domain;

/// <summary>
/// Verifica regras de domínio aplicados a anexos de imagem.
/// </summary>
public class ImageAttachmentRulesTest
{
    [Fact]
    public void Validate_WithAllowedContentTypeAndValidSize_DoesNotThrow()
    {
        // Arrange
        var contentType = "image/jpeg";
        var sizeInBytes = 1024L;

        // Act
        var exception = Record.Exception(
            () => ImageAttachmentRules.Validate(contentType, sizeInBytes)
        );

        // Assert
        Assert.Null(exception);
    }

    [Fact]
    public void Validate_WithDisallowedContentType_ThrowsArgumentException()
    {
        // Arrange
        var sizeInBytes = ImageAttachmentRules.MaxSizeInBytes + 1;

        // Act & Assert
        Assert.Throws<ArgumentException>(
            () => ImageAttachmentRules.Validate("image/png", sizeInBytes)
        );
    }

    // Define que o método é uma teoria de testes parametrizada
    [Theory]
    // Fornece o primeiro cenário de teste (Limite: zero)
    [InlineData(0L)]
    // Fornece o segundo cenário de teste (Limite: negativo)
    [InlineData(-1L)]
    public void Validate_WithZeroOrNegativeSize_ThrowsArgumentException(long sizeInBytes)
    {
        // Act & Assert
        Assert.Throws<ArgumentException>(
            () => ImageAttachmentRules.Validate("image/jpeg", sizeInBytes)
        );
    }
}
