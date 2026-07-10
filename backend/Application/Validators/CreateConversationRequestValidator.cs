using FluentValidation;
using Application.DTOs;

namespace Application.Validators;

/// <summary>
/// Valida CreateConversationRequest antes de chegar ao UseCase.
/// </summary>
public class CreateConversationRequestValidator : AbstractValidator<CreateConversationRequest>
{
    public CreateConversationRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty()
            .WithMessage("Title is required")
            .MaximumLength(255)
            .WithMessage("Title must be less than 255 characters");
    }
}