namespace Application.Abstractions;

/// <summary>
/// Controla o número de streams Anthropic simultâneos por instância da aplicação.
/// </summary>
public interface IStreamingConcurrencyGate
{
    /// <summary>
    /// Tenta adquirir uma lease sem colocar o pedido em espera.
    /// </summary>
    /// <returns>Lease adquirida, ou null quando o limite já foi atingido.</returns>
    IAsyncDisposable? TryAcquire();
}
