using Application.DTOs;
using Domain.Constants;
using FluentValidation;

namespace Application.Validators;

/// <summary>
/// Valida a criação de uma conversa antes do use case.
/// </summary>
public class CreateConversationRequestValidator : AbstractValidator<CreateConversationRequest>
{
    public CreateConversationRequestValidator()
    {
        RuleFor(request => request.Title)
            .NotEmpty()
            .WithMessage("Title is required")
            .MaximumLength(ConversationRules.MaxTitleLength)
            .WithMessage($"Title cannot exceed {ConversationRules.MaxTitleLength} characters");
    }
}
