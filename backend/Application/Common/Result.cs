using System.Diagnostics.CodeAnalysis;

namespace Application.Common;

/// <summary>
/// Representa o resultado de uma operação de negócio que pode falhar
/// de forma esperada (não excepcional). Usar em todos os métodos públicos
/// da Application Layer que podem falhar por motivos de regras de negócio.
/// </summary>
/// <typeparam name="T">Tipo do valor resultante.</typeparam>
public sealed class Result<T>
{
    /// <summary>
    /// Indica se a operação foi bem sucedida.
    /// Invariantes: se IsSuccess é true, Value não é null;
    /// se IsSuccess é false, ErrorMessage não é null.
    /// </summary>
    [MemberNotNullWhen(true, nameof(Value))]
    [MemberNotNullWhen(false, nameof(ErrorMessage))]
    public bool IsSuccess { get; init; }

    /// <summary>
    /// Valor devolvido em caso de sucesso. Nulo se IsSuccess é false.
    /// </summary>
    public T? Value { get; init; }

    /// <summary>
    /// Mensagem de erro legível em caso de falha. Nulo se IsSuccess é true.
    /// </summary>
    public string? ErrorMessage { get; init; }

    // Construtor privado -> força o uso dos factory methods abaixo,
    // para nunca existir um Result em estado inconsistente
    // Ex: (IsSuccess = true mas ErrorMessage preenchido)
    private Result(bool isSuccess, T? value, string? errorMessage)
    {
        IsSuccess = isSuccess;
        Value = value;
        ErrorMessage = errorMessage;
    }

    /// <summary>
    /// Cria um resultado de sucesso com o valor especificado.
    /// </summary>
    public static Result<T> Success(T value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new(true, value, null);
    }

    /// <summary>
    /// Cria um resultado de falha com a mensagem de erro especificada.
    /// </summary>
    public static Result<T> Failure(string errorMessage) => new(false, default, errorMessage);
}
