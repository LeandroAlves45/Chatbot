using System.Threading;
using System.Threading.Tasks;

namespace Application.Abstractions;

/// <summary>
/// Contrato para uma camada de cache de leitura/escrita rápida, usada pelos
/// use cases em padrão cache-aside. Implementado em Infrastructure usando Redis.
/// Qualquer falha de comunicação com o backend de cache é responsabilidade da implemntação
/// absorver -> este contrato nunca deve lançar exceções por causa de indisponibilidade do cache.
/// </summary>
public interface ICacheService
{
    /// <summary>
    /// Tenta obter um valor de cache, pela chave indicada.
    /// </summary>
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda um valor de cache com um tempo de vida (TTL) definido.
    /// </summary>
    /// <remarks>
    /// Se o cache estiver indisponível, a implementação regista um aviso e
    /// devolve sem lançar — a operação de escrita "falha silenciosamente"
    /// porque não é crítica para a correção do sistema, só para a performance.
    /// </remarks>
    Task SetAsync<T>(string key, T value, TimeSpan timeToLive, CancellationToken cancellationToken = default);

    /// <summary>
    /// Remove uma entrada do cache, tipicamente chamado após uma escrita bem sucedida na DB.
    /// </summary>
    Task RemoveAsync(string key, CancellationToken cancellationToken = default);
}
