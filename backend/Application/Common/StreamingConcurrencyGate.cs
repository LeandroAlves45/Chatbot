using Application.Abstractions;

namespace Application.Common;

/// <summary>
/// Rejeita novos streams quando a instância já atingiu o limite configurado.
/// </summary>
public sealed class StreamingConcurrencyGate : IStreamingConcurrencyGate, IDisposable
{
    private const int MaxConcurrentStreams = 2;
    private readonly SemaphoreSlim _semaphore = new(
        MaxConcurrentStreams,
        MaxConcurrentStreams
    );

    /// <summary>
    /// Tenta adquirir uma lease sem bloquear o pedido HTTP.
    /// </summary>
    /// <returns>Lease adquirida, ou null quando não existe capacidade.</returns>
    public IAsyncDisposable? TryAcquire()
    {
        return _semaphore.Wait(0)
            ? new Lease(_semaphore)
            : null;
    }

    public void Dispose() => _semaphore.Dispose();

    private sealed class Lease : IAsyncDisposable
    {
        private SemaphoreSlim? _semaphore;

        public Lease(SemaphoreSlim semaphore)
        {
            _semaphore = semaphore;
        }

        public ValueTask DisposeAsync()
        {
            Interlocked.Exchange(ref _semaphore, null)?.Release();
            return ValueTask.CompletedTask;
        }
    }
}
