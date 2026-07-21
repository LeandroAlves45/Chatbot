using Application.DTOs;
using FluentValidation;

namespace Application.Validators;

/// <summary>
/// Valida o contrato estrutural. Segurança de output pertence ao renderer e a
/// persistência EF continua parametrizada, por isso não existe allowlist de caracteres.
/// </summary>
public class SendMessageRequestValidator : AbstractValidator<SendMessageRequest>
{
    public const int MaxContentLength = 10000;

    public SendMessageRequestValidator()
    {
        RuleFor(request => request.Content)
            .NotNull()
            .WithMessage("Content is required")
            .MaximumLength(MaxContentLength)
            .WithMessage($"Content cannot exceed {MaxContentLength} characters");

        RuleFor(request => request)
            .Must(request =>
                !string.IsNullOrWhiteSpace(request.Content)
                || request.AttachmentId.HasValue
            )
            .WithMessage("Content or AttachmentId is required");

        RuleFor(request => request.AttachmentId)
            .Must(attachmentId => attachmentId is null || attachmentId != Guid.Empty)
            .WithMessage("AttachmentId must be a valid identifier");
    }
}
