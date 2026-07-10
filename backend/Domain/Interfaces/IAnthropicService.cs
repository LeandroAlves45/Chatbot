using Domain.Entities;

namespace Domain.Interfaces;

/// <summary>
/// Contrato para comunicação com o provider de IA Anthropic (Claude)
/// Implementado em Infrastructure usando SDK oficial Anthropic
/// </summary>
public interface IAnthropicService
{
    /// <summary>
    /// Envia o histórico de mensagens ao Claude e devolve o texto da resposta
    /// Chamada síncrona -> aguarda a resposta completa (sem streaming para já)
    /// </summary>
    Task<string> CallClaudeAsync(IReadOnlyList<Message> messages, CancellationToken cancellationToken = default);
}