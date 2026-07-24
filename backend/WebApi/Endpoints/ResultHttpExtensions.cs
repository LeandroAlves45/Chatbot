using Application.Common;

namespace WebApi.Endpoints;

/// <summary>
/// Centraliza o mapeamento de erros Application para respostas HTTP
/// </summary>
public static class ResultHttpExtensions
{
    /// <summary>
    /// Converte uma folha tipada numa resposta ProblemDetails sem expor exceções internas.
    /// </summary>
    public static IResult ToHttpProblem(this Error error)
    {
        var statusCode = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.TooManyRequests => StatusCodes.Status429TooManyRequests,
            ErrorType.Upstream => StatusCodes.Status502BadGateway,
            ErrorType.Unavailable => StatusCodes.Status503ServiceUnavailable,
            _ => StatusCodes.Status500InternalServerError
        };

        return Results.Problem(
            statusCode: statusCode,
            title: error.Code,
            detail: error.Message,
            extensions: new Dictionary<string, object?>
            {
                ["code"] = error.Code,
            }
        );
    }
}
