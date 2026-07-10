using FluentValidation;
using Application.Common;

namespace WebApi.Filters;

/// <summary>
/// Filtro para validar os requests antes de chegar ao UseCase.
/// </summary>
public class ValidationFilter<T> : IEndpointFilter where T : class
{
    private readonly IValidator<T>? _validator;

    // O ASP.NET Core injeta automaticamente o validador correto via DI se ele estiver registado
    public ValidationFilter(IValidator<T>? validator = null)
    {
        _validator = validator;
    }

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        // Se não houver nenhum validador registado para este tipo de objeto, deixa passar
        if (_validator is null)
        {
            return await next(context);
        }

        // Procura nos argumentos do endpoint pelo objeto que queremos validar (o DTO/Request)
        var argumentToValidate = context.Arguments
            .FirstOrDefault(arg => arg is T) as T;

        if (argumentToValidate is null)
        {
            return Results.BadRequest(new { error = $"Could not find request body of type {typeof(T).Name} to validate" });
        }

        // Procura nos argumentos do endpoint pelo objeto que queremos validar (o DTO/Request)
        var validationResult = await _validator.ValidateAsync(argumentToValidate, context.HttpContext.RequestAborted);

        // Se falhar, devolve logo o ValidationProblem (HTTP 400 estruturado com os erros)
        if (!validationResult.IsValid)
        {
            return Results.ValidationProblem(validationResult.ToDictionary());
        }

        // Se passou, passa para o próximo passo
        return await next(context);
    }
}