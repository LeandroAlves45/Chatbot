using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Application.DTOs;
using WebApi.Filters;
using System.Text.Json;

namespace WebApi.Tests.Unit;

/// <summary>
/// Verifica que ValidationFilter permite requests válidos, interrompe requests inválidos
/// e devolve respostas HTTP estruturadas sem executar o próximo filtro indevidamente.
/// </summary>
public class ValidationFilterTests
{
    private static readonly IServiceProvider ResultServices = new ServiceCollection()
        .AddLogging()
        .BuildServiceProvider();

    private sealed record HttpObservation(
        int StatusCode,
        string Body
    );

    /// <summary>
    /// Cria um contexto de invocação real de Minimal API para evitar depender de detalhes
    /// internos de mocks do ASP.NET Core.
    /// </summary>
    private static DefaultEndpointFilterInvocationContext CreateInvocationContext(params object[] arguments)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.RequestServices = ResultServices;
        httpContext.Response.Body = new MemoryStream();
        return new DefaultEndpointFilterInvocationContext(httpContext, arguments);
    }

    /// <summary>
    /// Executa o IResult devolvido pelo filtro e devolve o status e corpo HTTP observáveis.
    /// </summary>
    private static async Task<HttpObservation> ExecuteResult(IResult result, HttpContext httpContext)
    {
        if (result == null)
        {
            throw new ArgumentNullException(nameof(result));
        }
        await result.ExecuteAsync(httpContext);
        if (httpContext.Response.Body.CanSeek)
        {
            httpContext.Response.Body.Position = 0;
        }

        using var reader = new StreamReader(httpContext.Response.Body);
        string responseBodyText = await reader.ReadToEndAsync();
        return new HttpObservation(httpContext.Response.StatusCode, responseBodyText);
    }

    [Fact]
    public async Task InvokeAsync_WithoutRegisteredValidator_CallsNextAndReturnsItsResult()
    {
        // Arrange
        var filter = new ValidationFilter<CreateConversationRequest>(validator: null);
        var context = CreateInvocationContext(
            new CreateConversationRequest("Valid Title"));

        var expected = Results.Ok(new { message = "Next filter executed" });
        int nextInvocationCount = 0;
        EndpointFilterDelegate next = (ctx) =>
        {
            nextInvocationCount++;
            return ValueTask.FromResult<object?>(expected);
        };

        // Act
        var result = await filter.InvokeAsync(context, next);

        // Assert
        Assert.Same(expected, result);
        Assert.Equal(1, nextInvocationCount);
    }

    [Fact]
    public async Task InvokeAsync_WithoutArgumentOfExpectedType_ReturnsBadRequest()
    {
        // Arrange
        var mockValidator = new Mock<IValidator<CreateConversationRequest>>();
        var filter = new ValidationFilter<CreateConversationRequest>(mockValidator.Object);
        var context = CreateInvocationContext(
            new { InvalidArgument = "This is not a CreateConversationRequest" });
        int nextInvocationCount = 0;
        EndpointFilterDelegate next = (ctx) =>
        {
            nextInvocationCount++;
            return ValueTask.FromResult<object?>(Results.Ok());
        };

        // Act
        var result = Assert.IsAssignableFrom<IResult>(
            await filter.InvokeAsync(context, next));
        var http = await ExecuteResult(result, context.HttpContext);

        // Assert
        Assert.Equal(StatusCodes.Status400BadRequest, http.StatusCode);
        Assert.Contains("CreateConversationRequest", http.Body);
        Assert.Equal(0, nextInvocationCount);
    }

    [Fact]
    public async Task InvokeAsync_WithInvalidRequest_ReturnsValidationProblem()
    {
        // Arrange
        var mockValidator = new Mock<IValidator<CreateConversationRequest>>();
        var request = new CreateConversationRequest(""); // Invalid: Title is required

        mockValidator.Setup(validator => validator.ValidateAsync(
            It.IsAny<CreateConversationRequest>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult(
                [
                    new ValidationFailure("Title", "Title is required")
                ]));

        var filter = new ValidationFilter<CreateConversationRequest>(mockValidator.Object);
        var context = CreateInvocationContext(request);

        int nextInvocationCount = 0;
        EndpointFilterDelegate next = (ctx) =>
        {
            nextInvocationCount++;
            return ValueTask.FromResult<object?>(Results.Ok());
        };

        // Act
        var result = Assert.IsAssignableFrom<IResult>(
            await filter.InvokeAsync(context, next));
        var http = await ExecuteResult(result, context.HttpContext);

        using var document = JsonDocument.Parse(http.Body);

        var titleErrors = document.RootElement
            .GetProperty("errors")
            .GetProperty("Title");

        // Assert
        Assert.Equal(StatusCodes.Status400BadRequest, http.StatusCode);
        Assert.Contains(
            titleErrors.EnumerateArray(),
            e => e.GetString() == "Title is required");
        Assert.Equal(0, nextInvocationCount);
        mockValidator.Verify(
            v => v.ValidateAsync(It.Is<CreateConversationRequest>(
                r => r.Title == ""),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task InvokeAsync_WithValidRequest_CallsNextAndReturnsItsResult()
    {
        // Arrange
        var mockValidator = new Mock<IValidator<CreateConversationRequest>>();
        var request = new CreateConversationRequest("Valid Title");

        mockValidator.Setup(validator => validator.ValidateAsync(
            It.IsAny<CreateConversationRequest>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult()); // No validation errors

        var filter = new ValidationFilter<CreateConversationRequest>(mockValidator.Object);
        var context = CreateInvocationContext(request);
        using var requestAbortedSource = new CancellationTokenSource();
        context.HttpContext.RequestAborted = requestAbortedSource.Token;

        var expected = Results.Ok(new { message = "Next filter executed" });
        int nextInvocationCount = 0;
        EndpointFilterDelegate next = (ctx) =>
        {
            nextInvocationCount++;
            return ValueTask.FromResult<object?>(expected);
        };

        // Act
        var result = await filter.InvokeAsync(context, next);

        // Assert
        Assert.Same(expected, result);
        Assert.Equal(1, nextInvocationCount);
        mockValidator.Verify(
            v => v.ValidateAsync(It.Is<CreateConversationRequest>(
                r => r.Title == "Valid Title"),
                It.Is<CancellationToken>(token => token == requestAbortedSource.Token)),
                Times.Once);
    }
}
