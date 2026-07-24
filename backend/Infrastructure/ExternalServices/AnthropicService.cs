using System.Runtime.CompilerServices;
using Anthropic;
using Anthropic.Core;
using Anthropic.Models.Messages;
using Domain.Interfaces;
using Microsoft.Extensions.Configuration;
using DomainMessage = Domain.Entities.Message;

namespace Infrastructure.ExternalServices;

/// <summary>
/// Converte mensagens de domínio em pedidos Anthropic, incluindo anexos privados.
/// </summary>
public class AnthropicService : IAnthropicService
{
    private readonly AnthropicClient _anthropicClient;
    private readonly IImageStorageService _imageStorageService;
    private readonly string _model;

    /// <summary>
    /// Cria o serviço com o transporte HTTP configurado pelo SDK para uso em produção.
    /// </summary>
    /// <param name="configuration">Fonte de "ANTHROPIC_API_KEY" e "Anthropic:Model".</param>
    /// <param name="imageStorageService">
    /// Acesso ao bucket privado, usado para descarregar o anexo de uma mensagem antes de
    /// a converter num bloco multimodal.
    /// </param>
    public AnthropicService(
        IConfiguration configuration,
        IImageStorageService imageStorageService)
        : this(configuration, imageStorageService, null)
    {
    }

    /// <summary>
    /// Permite substituir o transporte HTTP sem expor essa seam na API pública nem
    /// duplicar a validação da configuração e a seleção do modelo.
    /// </summary>
    /// <param name="configuration">Fonte de "ANTHROPIC_API_KEY" e "Anthropic:Model".</param>
    /// <param name="imageStorageService">Acesso ao bucket privado para anexos multimodais.</param>
    /// <param name="httpClient">
    /// Transporte substituível apenas em testes. É <see langword="null"/> em produção, caso em
    /// que o SDK usa o seu próprio <see cref="HttpClient"/> interno.
    /// </param>
    /// <exception cref="InvalidOperationException">
    /// Lançada se ANTHROPIC_API_KEY não estiver configurada -> falha rápida no startup.
    /// </exception>
    internal AnthropicService(
        IConfiguration configuration,
        IImageStorageService imageStorageService,
        HttpClient? httpClient)
    {
        var anthropicApiKey = configuration["ANTHROPIC_API_KEY"];

        if (string.IsNullOrWhiteSpace(anthropicApiKey))
            throw new InvalidOperationException("ANTHROPIC_API_KEY not configured");

        var options = httpClient is null
            ? new ClientOptions { ApiKey = anthropicApiKey }
            : new ClientOptions { ApiKey = anthropicApiKey, HttpClient = httpClient };

        _anthropicClient = new AnthropicClient(options);
        _imageStorageService = imageStorageService;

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
        var anthropicMessages = new List<MessageParam>(messages.Count);

        foreach (var message in messages)
        {
            anthropicMessages.Add(
                await ToMessageParamAsync(message, cancellationToken)
            );
        }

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

    /// <summary>
    /// Cria conteúdo textual simples ou uma lista multimodal quando existe anexo.
    /// </summary>
    /// <param name="message">Mensagem de domínio já persistida, com anexo opcional.</param>
    /// <param name="cancellationToken">Cancelamento propagado até ao download do Storage.</param>
    /// <exception cref="InvalidOperationException">
    /// Lançada quando o anexo pertence a uma mensagem do assistente, quando o objeto já não
    /// existe no Storage, ou quando o content-type guardado diverge do persistido em metadata.
    /// </exception>
    private async Task<MessageParam> ToMessageParamAsync(
        DomainMessage message,
        CancellationToken cancellationToken)
    {
        var role = message.Role == "user" ? Role.User : Role.Assistant;

        if (message.Attachment is null)
        {
            return new MessageParam
            {
                Role = role,
                Content = message.Content
            };
        }

        // Conversation.AddMessage já impede esta combinação no caminho normal de escrita,
        // mas este método também processa histórico lido diretamente da BD — uma segunda
        // fronteira independente é a única forma de apanhar dados que a contornem.
        if (message.Role != "user")
            throw new InvalidOperationException(
                "Assistant messages cannot contain image attachments"
            );

        var storedImage = await _imageStorageService.DownloadAsync(
            message.Attachment.StoragePath,
            cancellationToken
        ) ?? throw new InvalidOperationException(
            "Attachment metadata exists but the storage object is missing"
        );

        // O ContentType persistido na tabela Attachments é a fonte confiável (validado no
        // upload); este confronto com o valor devolvido pelo Storage só existe para detetar
        // divergência externa, por exemplo um objeto substituído manualmente no bucket.
        if (!string.Equals(
            storedImage.ContentType,
            message.Attachment.ContentType,
            StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Stored attachment content type does not match metadata"
            );
        }

        var source = new Base64ImageSource
        {
            Data = Convert.ToBase64String(storedImage.Content.Span),
            MediaType = message.Attachment.ContentType
        };

        List<ContentBlockParam> blocks =
        [
            new ImageBlockParam(source)
        ];

        if (!string.IsNullOrWhiteSpace(message.Content))
            blocks.Add(new TextBlockParam(message.Content));

        return new MessageParam
        {
            Role = role,
            Content = blocks
        };
    }
}
