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
            .Must(url => Uri.TryCreate(url, UriKind.Absolute, out _))
            .When(x => !string.IsNullOrEmpty(x.ImageUrl))
            .WithMessage("ImageUrl must be a valid URL");
    }
}