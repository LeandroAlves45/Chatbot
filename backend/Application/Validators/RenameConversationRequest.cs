using Application.DTOs;
using Domain.Constants;
using FluentValidation;

namespace Application.Validators;

/// <summary>
/// Valida o rename com a mesma regra usada na criação e no domínio.
/// </summary>
public class RenameConversationRequestValidator : AbstractValidator<RenameConversationRequest>
{
    public RenameConversationRequestValidator()
    {
        RuleFor(request => request.Title)
            .NotEmpty()
            .WithMessage("Title is required")
            .MaximumLength(ConversationRules.MaxTitleLength)
            .WithMessage($"Title cannot exceed {ConversationRules.MaxTitleLength} characters");
    }
}
