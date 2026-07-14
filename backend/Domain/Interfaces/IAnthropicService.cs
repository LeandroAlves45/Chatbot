using Domain.Entities;

namespace Domain.Interfaces;

/// <summary>
/// Contrato para comunicação com o provider de IA Anthropic (Claude)
/// Implementado em Infrastructure usando SDK oficial Anthropic
/// </summary>
public interface IAnthropicService
{
    /// <summary>
    /// Envia o histórico de mensagens ao Claude e devolve os pedaços (chunks)
    /// de texto da resposta à medida que chegam (streaming).
    /// Quem consome esta sequência é responsável por acumular o texto completo
    /// se precisar dele.
    /// </summary>
    IAsyncEnumerable<string> StreamClaudeAsync(
        IReadOnlyList<Message> messages,
        CancellationToken cancellationToken = default
    );
}