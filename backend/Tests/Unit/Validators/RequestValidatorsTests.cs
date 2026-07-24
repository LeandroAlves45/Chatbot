using Application.DTOs;
using Application.Validators;
using Domain.Constants;
using FluentValidation.TestHelper;

namespace Tests.Unit.Validators;

/// <summary>
/// Confirma que a criação de conversas respeita a mesma regra de título do Domain.
/// </summary>
public sealed class CreateConversationRequestValidatorTests
{
    private readonly CreateConversationRequestValidator _validator = new();

    [Fact]
    public void Validate_WithEmptyTitle_HasRequiredError()
    {
        var request = new CreateConversationRequest(string.Empty);

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(request => request.Title)
            .WithErrorMessage("Title is required");
    }

    [Fact]
    public void Validate_WithTitleLongerThanLimit_HasMaximumLengthError()
    {
        var request = new CreateConversationRequest(
            new string('a', ConversationRules.MaxTitleLength + 1)
        );

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(request => request.Title)
            .WithErrorMessage(
                $"Title cannot exceed {ConversationRules.MaxTitleLength} characters"
            );
    }

    [Fact]
    public void Validate_WithTitleAtLimit_HasNoValidationErrors()
    {
        var request = new CreateConversationRequest(
            new string('a', ConversationRules.MaxTitleLength)
        );

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }
}

/// <summary>
/// Confirma que o rename usa a mesma fronteira de título da criação e do Domain.
/// </summary>
public sealed class RenameConversationRequestValidatorTests
{
    private readonly RenameConversationRequestValidator _validator = new();

    [Fact]
    public void Validate_WithEmptyTitle_HasRequiredError()
    {
        var request = new RenameConversationRequest(string.Empty);

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(request => request.Title)
            .WithErrorMessage("Title is required");
    }

    [Fact]
    public void Validate_WithTitleLongerThanLimit_HasMaximumLengthError()
    {
        var request = new RenameConversationRequest(
            new string('a', ConversationRules.MaxTitleLength + 1)
        );

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(request => request.Title)
            .WithErrorMessage(
                $"Title cannot exceed {ConversationRules.MaxTitleLength} characters"
            );
    }

    [Fact]
    public void Validate_WithTitleAtLimit_HasNoValidationErrors()
    {
        var request = new RenameConversationRequest(
            new string('a', ConversationRules.MaxTitleLength)
        );

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }
}

/// <summary>
/// Confirma o contrato de entrada sem bloquear código, URLs ou Unicode válido.
/// </summary>
public sealed class SendMessageRequestValidatorTests
{
    private readonly SendMessageRequestValidator _validator = new();

    [Theory]
    [InlineData("Consulta https://example.com?a=1&b=2")]
    [InlineData("if (value != null) { return value; }")]
    [InlineData("Olá, posso usar ç, ã e €?")]
    public void Validate_WithNormalPrompt_IsValid(string content)
    {
        var request = new SendMessageRequest(content, null);

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_WithAttachmentAndEmptyContent_IsValid()
    {
        var request = new SendMessageRequest(string.Empty, Guid.NewGuid());

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_WithoutContentOrAttachment_IsInvalid()
    {
        var request = new SendMessageRequest("   ", null);

        var result = _validator.TestValidate(request);

        Assert.Contains(
            result.Errors,
            error => error.ErrorMessage == "Content or AttachmentId is required"
        );
    }

    [Fact]
    public void Validate_WithNullContent_IsInvalidWithoutThrowing()
    {
        // JSON pode conter null apesar do tipo não anulável; a boundary deve rejeitá-lo.
        var request = new SendMessageRequest(null!, Guid.NewGuid());

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(request => request.Content)
            .WithErrorMessage("Content is required");
    }

    [Fact]
    public void Validate_WhenContentExceedsLimit_IsInvalid()
    {
        var request = new SendMessageRequest(
            new string('a', SendMessageRequestValidator.MaxContentLength + 1),
            null
        );

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(request => request.Content)
            .WithErrorMessage(
                $"Content cannot exceed {SendMessageRequestValidator.MaxContentLength} characters"
            );
    }

    [Fact]
    public void Validate_WithContentAtLimit_IsValid()
    {
        var request = new SendMessageRequest(
            new string('a', SendMessageRequestValidator.MaxContentLength),
            null
        );

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_WithEmptyAttachmentId_IsInvalid()
    {
        var request = new SendMessageRequest("Valid content", Guid.Empty);

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(request => request.AttachmentId)
            .WithErrorMessage("AttachmentId must be a valid identifier");
    }
}
