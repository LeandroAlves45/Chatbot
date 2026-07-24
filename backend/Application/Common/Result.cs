using System.Diagnostics.CodeAnalysis;

namespace Application.Common;

/// <summary>
/// Representa o resultado de uma operação que pode falhar de forma esperada.
/// </summary>
/// <typeparam name="T">Tipo do valor resultante.</typeparam>
public sealed class Result<T>
{
    /// <summary>
    /// Indica se a operação foi bem sucedida.
    /// Invariantes: se IsSuccess é true, Value não é null;
    /// se IsSuccess é false, Error não é null.
    /// </summary>
    [MemberNotNullWhen(true, nameof(Value))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess { get; }

    /// <summary>
    /// Valor devolvido em caso de sucesso. Nulo se IsSuccess é false.
    /// </summary>
    public T? Value { get; }

    /// <summary>
    /// Mensagem de erro legível em caso de falha. Recebe do file Error.cs.
    /// </summary>
    public Error? Error { get; }

    // Construtor privado -> força o uso dos factory methods abaixo,
    // para nunca existir um Result em estado inconsistente
    // Ex: (IsSuccess = true mas ErrorMessage preenchido)
    private Result(bool isSuccess, T? value, Error? error)
    {
        IsSuccess = isSuccess;
        Value = value;
        Error = error;
    }

    /// <summary>
    /// Cria um resultado de sucesso e rejeita valores nulos.
    /// </summary>
    public static Result<T> Success(T value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new Result<T>(true, value, null);
    }

    /// <summary>
    /// Cria uma falha esperada com código e categoria estáveis.
    /// </summary>
    public static Result<T> Failure(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new Result<T>(false, default, error);
    }
}
