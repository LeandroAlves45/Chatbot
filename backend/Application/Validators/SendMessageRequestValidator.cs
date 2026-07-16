using FluentValidation;
using Application.DTOs;

namespace Application.Validators;

/// <summary>
/// Valida SendMessageRequest antes de chegar ao UseCase.
/// </summary>
public class SendMessageRequestValidator : AbstractValidator<SendMessageRequest>
{
    // Regex Unicode-safe: permite letras (\p{L}) e números (\p{N}) de qualquer
    // língua, espaços, e pontuação comum.
    private const string ContentPattern = @"^[\p{L}\p{N}\s.,!?'""\-]*$";

    public SendMessageRequestValidator()
    {
        RuleFor(x => x.Content)
            .NotEmpty()
            .WithMessage("Content must not be empty")
            .MaximumLength(10000)
            .WithMessage("Content must be less than 10000 characters")
            .Matches(ContentPattern)
            .WithMessage("The content contains invalid characters");

        RuleFor(x => x.ImageUrl)
            // ImageUrl é opcional (nullable) — só valida formato SE vier preenchido
            .Must(BeAnUploadedImagePath)
            .When(x => !string.IsNullOrEmpty(x.ImageUrl))
            .WithMessage("ImageUrl must reference a previously uploaded image");
    }

    /// <summary>
    /// Confirma que ImageUrl é um caminho relativo gerado pelo próprio serviço
    /// de upload (/uploads/{conversationId}/{ficheiro}), nunca uma URL absoluta
    /// arbitrária fornecida pelo cliente — evita que este campo seja usado para
    /// referenciar recursos externos (SSRF, tracking pixels).
    /// </summary>
    private static bool BeAnUploadedImagePath(string? url) =>
        url is not null
        && url.StartsWith("/uploads/", StringComparison.Ordinal)
        && !url.Contains("..", StringComparison.Ordinal)
        && Uri.TryCreate(url, UriKind.Relative, out _);
}