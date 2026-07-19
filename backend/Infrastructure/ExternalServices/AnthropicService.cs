using System.Runtime.CompilerServices;
using Domain.Interfaces;
using Domain.Entities;
using Microsoft.Extensions.Configuration;
using Anthropic;
using Anthropic.Core;
using Anthropic.Models.Messages;
using DomainMessage = Domain.Entities.Message;

namespace Infrastructure.ExternalServices;

/// <summary>
/// Implementação IAnthropicService usando SDK oficial Anthropic
/// Streaming: emite o texto da resposta à medida que o Claude a gera,
/// em vez de esperar pela resposta completa
/// </summary>
public class AnthropicService : IAnthropicService
{
    private readonly AnthropicClient _anthropicClient;
    private readonly string _model;

    /// <summary>
    /// Cria o serviço com o transporte HTTP configurado pelo SDK para uso em produção.
    /// </summary>
    public AnthropicService(IConfiguration configuration) : this(configuration, null)
    {
    }

    /// <summary>
    /// Permite substituir o transporte HTTP sem expor essa seam na API pública nem
    /// duplicar a validação da configuração e a seleção do modelo.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Lançada se ANTHROPIC_API_KEY não estiver configurada -> falha rápida no startup.
    /// </exception>
    internal AnthropicService(IConfiguration configuration, HttpClient? httpClient)
    {
        var anthropicApiKey = configuration["ANTHROPIC_API_KEY"];

        if (string.IsNullOrWhiteSpace(anthropicApiKey))
        {
            throw new InvalidOperationException("ANTHROPIC_API_KEY not configured");
        }

        var options = httpClient is null
            ? new ClientOptions { ApiKey = anthropicApiKey }
            : new ClientOptions { ApiKey = anthropicApiKey, HttpClient = httpClient };

        _anthropicClient = new AnthropicClient(options);

        // Nome do modelo também vem de configuração, não hardcoded —
        // facilita trocar de modelo (ex. Sonnet -> Haiku) sem recompilar
        _model = configuration["Anthropic:Model"] ?? "claude-haiku-4-5";
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<string> StreamClaudeAsync(
        IReadOnlyList<DomainMessage> messages,
        [EnumeratorCancellation] CancellationToken cancellationToken = default
    )
    {
        // Converte as entidades de Domain para o formato esperado pelo SDK
        var anthropicMessages = messages
            .Select(m => new MessageParam
            {
                Role = m.Role == "user" ? Role.User : Role.Assistant,
                Content = m.Content
            })
            .ToList();

        var parameters = new MessageCreateParams
        {
            Model = _model,
            MaxTokens = 4096,
            Messages = anthropicMessages
        };

        // CreateStreaming devolve diretamente IAsyncEnumerable<RawMessageStreamEvent>.
        // Não existe Stream=true. Como a sequência é lazy, falhas antes do primeiro
        // chunk e falhas a meio surgem durante a iteração e propagam para SafelyStream
        // no SendMessageUseCase, que remove os detalhes internos do SDK.

        var sdkEvents = _anthropicClient.Messages.CreateStreaming(parameters, cancellationToken);

        await foreach (var evt in sdkEvents.WithCancellation(cancellationToken))
        {
            // O SDK devolve vários tipos de evento (message_start, content_block_start,
            // content_block_delta, content_block_stop, message_stop, ...).
            // Só nos interessa o delta de texto — os outros tipos, ignora (continue).
            if (evt.TryPickContentBlockDelta(out var deltaEvent)
                && deltaEvent.Delta.TryPickText(out var textDelta))
            {
                yield return textDelta.Text;
            }
        }
    }
}
