using FluentValidation.TestHelper;
using Application.DTOs;
using Application.Validators;
using Xunit;

namespace Tests.Unit.Validators;


/// <summary>
/// Verifica as regras de validação dos requests de criação, renomeação e envio de mensagens.
/// Os validators são agrupados porque não têm dependências e representam a mesma fronteira
/// de validação de input da Application layer.
/// </summary>
public class RequestValidatorsTests
{
    public class CreateConversationRequestValidatorSection
    {
        private readonly CreateConversationRequestValidator _validator;

        public CreateConversationRequestValidatorSection()
        {
            _validator = new CreateConversationRequestValidator();
        }

        [Fact]
        public void Validate_WithEmptyTitle_HasRequiredError()
        {
            // Arrange
            var title = "";
            var request = new CreateConversationRequest(title);

            // Act
            var result = _validator.TestValidate(request);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.Title)
                .WithErrorMessage("Title is required");
        }

        [Fact]
        public void Validate_WithTitleLongerThan255Characters_HasMaximumLengthError()
        {
            // Arrange
            var title = new string('a', 256);
            var request = new CreateConversationRequest(title);

            // Act
            var result = _validator.TestValidate(request);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.Title)
                .WithErrorMessage("Title must be less than 255 characters");
        }

        [Fact]
        public void Validate_WithTitleAt255Characters_HasNoValidationErrors()
        {
            // Arrange
            var request = new CreateConversationRequest(new string('a', 255));

            // Act
            var result = _validator.TestValidate(request);

            // Assert
            result.ShouldNotHaveValidationErrorFor(x => x.Title);
        }

        [Fact]
        public void Validate_WithValidTitle_HasNoValidationErrors()
        {
            // Arrange
            var request = new CreateConversationRequest("Valid Title");

            // Act
            var result = _validator.TestValidate(request);

            // Assert
            result.ShouldNotHaveValidationErrorFor(x => x.Title);
        }
    }

    public class RenameConversationRequestValidatorSection
    {
        private readonly RenameConversationRequestValidator _validator;

        public RenameConversationRequestValidatorSection()
        {
            _validator = new RenameConversationRequestValidator();
        }

        [Fact]
        public void Validate_WithEmptyTitle_HasRequiredError()
        {
            // Arrange
            var title = "";
            var request = new RenameConversationRequest(title);

            // Act
            var result = _validator.TestValidate(request);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.Title)
                .WithErrorMessage("Title is required");
        }

        [Fact]
        public void Validate_WithTitleLongerThan200Characters_HasMaximumLengthError()
        {
            // Arrange
            var request = new RenameConversationRequest(new string('a', 201));

            // Act
            var result = _validator.TestValidate(request);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.Title)
                .WithErrorMessage("Title must be less than 200 characters");
        }

        [Fact]
        public void Validate_WithTitleAt200Characters_HasNoValidationErrors()
        {
            // Arrange

            var request = new RenameConversationRequest(new string('a', 200));

            // Act
            var result = _validator.TestValidate(request);

            // Assert
            result.ShouldNotHaveValidationErrorFor(x => x.Title);
        }

        [Fact]
        public void Validate_WithValidTitle_HasNoValidationErrors()
        {
            // Arrange
            var request = new RenameConversationRequest("Valid Title");

            // Act
            var result = _validator.TestValidate(request);

            // Assert
            result.ShouldNotHaveValidationErrorFor(x => x.Title);
        }
    }

    public class SendMessageRequestValidatorContentSection
    {
        private readonly SendMessageRequestValidator _validator;

        public SendMessageRequestValidatorContentSection()
        {
            _validator = new SendMessageRequestValidator();
        }

        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        public void Validate_WithEmptyOrWhitespaceContent_HasRequiredError(string content)
        {
            // Arrange
            var request = new SendMessageRequest(content, null);

            // Act
            var result = _validator.TestValidate(request);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.Content)
                .WithErrorMessage("Content must not be empty");
        }

        [Fact]
        public void Validate_WithContentLongerThan1000Characters_HasMaximumLengthError()
        {
            // Arrange
            var request = new SendMessageRequest(new string('a', 10001), null);

            // Act
            var result = _validator.TestValidate(request);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.Content)
                .WithErrorMessage("Content must be less than 10000 characters");
        }

        [Fact]
        public void Validate_WithContentAt1000Characters_HasNoValidationErrors()
        {
            // Arrange
            var request = new SendMessageRequest(new string('a', 1000), null);

            // Act
            var result = _validator.TestValidate(request);

            // Assert
            result.ShouldNotHaveValidationErrorFor(x => x.Content);
        }

        [Theory]
        [InlineData("<script")]
        [InlineData("{{injection}}")]
        [InlineData("Text\0WithNullChar")]
        public void Validate_WithInvalidCharactersInContent_HasInvalidCharactersError(string content)
        {
            // Arrange
            var request = new SendMessageRequest(content, null);

            // Act
            var result = _validator.TestValidate(request);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.Content)
                .WithErrorMessage("The content contains invalid characters");
        }

        [Fact]
        public void Validate_WithUnicodeLettersAndAllowedPunctuation_HasNoValidationErrors()
        {
            // Arrange
            var request = new SendMessageRequest("Hello, world! Ça va?", null);

            // Act
            var result = _validator.TestValidate(request);

            // Assert
            result.ShouldNotHaveValidationErrorFor(x => x.Content);
        }
    }

    public class SendMessageRequestValidatorImageUrlSection
    {
        private readonly SendMessageRequestValidator _validator;

        public SendMessageRequestValidatorImageUrlSection()
        {
            _validator = new SendMessageRequestValidator();
        }

        [Fact]
        public void Validate_WithNullImageUrl_DoesNotValidateImageUrl()
        {
            // Arrange
            string validString = "Valid content";
            var request = new SendMessageRequest(validString, null);

            // Act
            var result = _validator.TestValidate(request);

            // Assert
            result.ShouldNotHaveValidationErrorFor(x => x.ImageUrl);
        }

        [Theory]
        [InlineData("https://evil.com/tracker.png")]
        [InlineData("/uploads/../../etc/passwd")]
        [InlineData("uploads/photo.png")]
        public void Validate_WithInvalidUploadImagePath_HasImageUrlError(string imageUrl)
        {
            // Arrange
            var request = new SendMessageRequest("Valid content", imageUrl);

            // Act
            var result = _validator.TestValidate(request);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.ImageUrl)
                .WithErrorMessage("ImageUrl must reference a previously uploaded image");
        }

        [Fact]
        public void Validate_WithValidUploadImagePath_HasNoImageUrlError()
        {
            // Arrange
            var request = new SendMessageRequest("Valid content", "/uploads/{conversationId}/photo.png");

            // Act
            var result = _validator.TestValidate(request);

            // Assert
            result.ShouldNotHaveValidationErrorFor(x => x.ImageUrl);
        }
    }
}

