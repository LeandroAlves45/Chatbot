using FluentValidation;
using Application.DTOs;

namespace Application.Validators;

/// <summary>
/// Valida RenameConversationRequest antes de chegar ao UseCase.
/// </summary>
public class RenameConversationRequestValidator : AbstractValidator<RenameConversationRequest>
{
    public RenameConversationRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty()
            .WithMessage("Title is required")
            .MaximumLength(200)
            .WithMessage("Title must be less than 200 characters");
    }
}
