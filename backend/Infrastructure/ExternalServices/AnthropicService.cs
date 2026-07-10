using System;
using System.Collections.Generic;
using Domain.Interfaces;
using Microsoft.Extensions.Configuration;
using Anthropic;
using Anthropic.Core;
using Anthropic.Models.Messages;
using DomainMessage = Domain.Entities.Message;

namespace Infrastructure.ExternalServices;

/// <summary>
/// Implementação IAnthropicService usando SDK oficial Anthropic
/// Chamada síncrona: aguarda a resposta completa do Claude (sem streaming para já)
/// </summary>
public class AnthropicService : IAnthropicService
{
    private readonly AnthropicClient _anthropicClient;
    private readonly string _model;

    /// <summary>
    /// Constrói o cliente da Anthropic lendo a API key da configuração
    /// (user secrets em dev, environment variables em prod).
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Lançada se ANTHROPIC_API_KEY não estiver configurada -> falha rápida no startup.
    /// </exception>
    public AnthropicService(IConfiguration configuration)
    {
        var anthropicApiKey = configuration["ANTHROPIC_API_KEY"];

        if (string.IsNullOrWhiteSpace(anthropicApiKey))
        {
            throw new InvalidOperationException("ANTHROPIC_API_KEY not configured");
        }

        _anthropicClient = new AnthropicClient(new ClientOptions { ApiKey = anthropicApiKey });

        // Nome do modelo também vem de configuração, não hardcoded —
        // facilita trocar de modelo (ex. Sonnet -> Haiku) sem recompilar
        _model = configuration["Anthropic:Model"] ?? "claude-haiku-4-5";
    }

    /// <inheritdoc />
    public async Task<string> CallClaudeAsync(
        IReadOnlyList<DomainMessage> messages,
        CancellationToken cancellationToken = default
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

        try
        {
            var parameters = new MessageCreateParams
            {
                Model = _model,
                MaxTokens = 4096,
                Messages = anthropicMessages
            };

            var response = await _anthropicClient.Messages.Create(parameters, cancellationToken);

            // A resposta do SDK vem em blocos de conteúdo (texto, imagens, etc.)
            // Para o MVP só tratamos texto —> concatena os blocos de texto
            var textBlocks = response.Content
                .Select(c => c.Match(
                    text => text.Text,
                    thinking => (string?)null,
                    redactedThinking => (string?)null,
                    toolUse => (string?)null,
                    serverToolUse => (string?)null,
                    webSearchResult => (string?)null,
                    webFetchResult => (string?)null,
                    codeExecResult => (string?)null,
                    bashExecResult => (string?)null,
                    textEditorResult => (string?)null,
                    toolSearchResult => (string?)null,
                    containerUpload => (string?)null
                ))
                .Where(text => text is not null);

            return string.Join(string.Empty, textBlocks);
        }
        catch (Exception ex)
        {
            // Não expor detalhes internos do erro da Anthropic ao cliente final
            throw new InvalidOperationException("Failed to communicate with Claude", ex);
        }
    }
}