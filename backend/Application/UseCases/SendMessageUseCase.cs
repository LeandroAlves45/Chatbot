using Application.Abstractions;
using Application.Common;
using Application.DTOs;
using Domain.Entities;
using Domain.Interfaces;
using System.Runtime.CompilerServices;
using System.Text;
using Microsoft.Extensions.Logging;

namespace Application.UseCases;

/// <summary>
/// Persiste a mensagem do utilizador antes do streaming e transmite a resposta
/// do assistente, mantendo persistência e cache consistentes.
/// </summary>
public class SendMessageUseCase
{
    private readonly IConversationRepository _conversationRepository;
    private readonly IAnthropicService _anthropicService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cacheService;
    private readonly IAttachmentRepository _attachmentRepository;
    private readonly ILogger<SendMessageUseCase> _logger;

    /// <summary>
    /// Injeta os repositórios e serviços via DI
    /// </summary>
    public SendMessageUseCase(
        IConversationRepository conversationRepository,
        IAnthropicService anthropicService,
        IUnitOfWork unitOfWork,
        ICacheService cacheService,
        IAttachmentRepository attachmentRepository,
        ILogger<SendMessageUseCase> logger
    )
    {
        _conversationRepository = conversationRepository;
        _anthropicService = anthropicService;
        _unitOfWork = unitOfWork;
        _cacheService = cacheService;
        _attachmentRepository = attachmentRepository;
        _logger = logger;
    }

    /// <summary>
    /// Valida a conversa e persiste a mensagem do utilizador antes de iniciar
    /// o streaming, garantindo que a mensagem não se perde se o fornecedor falhar.
    /// </summary>
    public async Task<Result<StreamPreparation>> PrepareAsync(
        Guid conversationId,
        SendMessageRequest request,
        CancellationToken cancellationToken = default
    )
    {

        // Verifica se a conversa existe
        var conversation = await _conversationRepository.GetByIdWithMessagesAsync(conversationId, cancellationToken);

        if (conversation is null)
        {
            return Result<StreamPreparation>.Failure(ApplicationErrors.ConversationNotFound);
        }

        Attachment? attachment = null;

        if (request.AttachmentId.HasValue)
        {
            attachment = await _attachmentRepository.GetAvailableAsync(
                request.AttachmentId.Value,
                conversationId,
                cancellationToken);

            if (attachment is null)
                //Uma resposta uniforme não revela se o ID pertence a outra conversa
                return Result<StreamPreparation>.Failure(ApplicationErrors.AttachmentNotFound);
        }

        // Regra de negócio: Adiciona a mensagem do utilizador e retém a referência da entidade criada
        var userMessage = conversation.AddMessage("user", request.Content, attachment?.Id);

        // A navegação é necessária para o pedido multimodal desta mesma operação.
        userMessage.Attachment = attachment;

        // Persiste JÁ a mensagem do utilizador —> garante que a mensagem não se perde se o streaming falhar depois
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // A escrita já foi confirmada. A invalidação não deve ser abandonada
        // apenas porque o cliente deixou de aguardar pela resposta.
        await InvalidateConversationReadsAsync(conversationId, cancellationToken);

        return Result<StreamPreparation>.Success(
            new StreamPreparation(
                conversation,
                userMessage,
                MessageResponseMapper.ToResponse(userMessage)
            )
        );
    }

    /// <summary>
    /// Transmite a resposta do assistente e persiste a mensagem apenas quando
    /// o fornecedor termina o streaming com sucesso.
    /// </summary>
    public async IAsyncEnumerable<StreamEvent<SendMessageResponse>> StreamAssistantReplyAsync(
        StreamPreparation preparation,
        [EnumeratorCancellation] CancellationToken cancellationToken = default
    )
    {
        var orderedHistory = preparation.Conversation.Messages
            .OrderBy(message => message.CreatedAt)
            .ThenBy(message => message.Id)
            .ToList();

        var accumulatedContent = new StringBuilder();

        // SafelyStream: o C# não permite "yield return"
        // dentro de um try/catch que tenha catch — só dentro de try/finally.
        // Como StreamClaudeAsync pode lançar exceção a meio da iteração,
        // envolvemos cada chunk num pequeno wrapper que apanha a exceção e
        // transforma-a num "sinal de falha" dentro da própria sequência,
        // em vez de deixar a exceção atravessar este método onde há yield.
        await foreach (var item in SafelyStream(preparation.Conversation.Id, orderedHistory, cancellationToken))
        {
            if (item.Error is not null)
            {
                yield return StreamEvent<SendMessageResponse>.Failure(item.Error);
                yield break;
            }
            accumulatedContent.Append(item.Text);
            yield return StreamEvent<SendMessageResponse>.Chunk(item.Text!);
        }

        var assistantContent = accumulatedContent.ToString();

        if (string.IsNullOrWhiteSpace(assistantContent))
        {
            _logger.LogWarning(
                "Anthropic completed without text for conversation {ConversationId}.",
                preparation.Conversation.Id
            );

            yield return StreamEvent<SendMessageResponse>.Failure(
                ApplicationErrors.EmptyAssistantResponse
            );
            yield break;
        }

        // Chegou aqui só se o streaming terminou sem erro (não passou pelo "yield break" acima)
        var assistantMessage = preparation.Conversation.AddMessage(
            "assistant",
            assistantContent,
            null
        );

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // A segunda escrita volta a alterar as mensagens e o UpdatedAt.
        // A invalidação tem de acontecer antes de emitir o evento terminal.
        await InvalidateConversationReadsAsync(
            preparation.Conversation.Id,
            cancellationToken
        );

        yield return StreamEvent<SendMessageResponse>.Done(
            new SendMessageResponse(
                UserMessage: MessageResponseMapper.ToResponse(preparation.UserMessageEntity),
                AssistantMessage: MessageResponseMapper.ToResponse(assistantMessage)
            )
        );
    }

    // ─────────────────────────────────────────────
    // Helpers privados do módulo
    // ─────────────────────────────────────────────

    /// <summary>
    ///  Converte falhas inesperadas do fornecedor num resultado seguro do stream,
    /// preservando o cancelamento cooperativo como cancelamento real.
    /// </summary>
    private async IAsyncEnumerable<ChunkOrError> SafelyStream(
        Guid conversationId,
        IReadOnlyList<Message> messages,
        [EnumeratorCancellation] CancellationToken cancellationToken = default
    )
    {
        // O enumerator do SDK detém a resposta HTTP/stream subjacente e tem de ser
        // libertado mesmo em erro, cancelamento ou yield break.
        await using var enumerator = _anthropicService
            .StreamClaudeAsync(messages, cancellationToken)
            .GetAsyncEnumerator(cancellationToken);

        while (true)
        {
            bool hasNext;
            Error? error = null;

            try
            {
                hasNext = await enumerator.MoveNextAsync();
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                // O método exterior não pode interpretar cancelamento
                // como conclusão bem-sucedida do streaming.
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Anthropic streaming failed for conversation {ConversationId}.",
                    conversationId
                );

                // Detalhes internos do SDK não podem atravessar a boundary.
                error = ApplicationErrors.UpstreamFailure;
                hasNext = false;
            }

            if (error is not null)
            {
                yield return ChunkOrError.Failure(error);
                yield break;
            }

            if (!hasNext)
                yield break;

            yield return ChunkOrError.Success(enumerator.Current);
        }
    }

    /// <summary>
    /// Invalida as projeções de leitura alteradas pela persistência de mensagens.
    /// </summary>
    private async Task InvalidateConversationReadsAsync(Guid conversationId, CancellationToken cancellationToken = default)
    {
        await _cacheService.RemoveAsync(CacheKeys.ConversationsMessages(conversationId), CancellationToken.None);
        await _cacheService.RemoveAsync(CacheKeys.ConversationsList, CancellationToken.None);
    }

    /// <summary>
    /// Resultado da fase de preparação: a conversa (já com a mensagem do utilizador
    /// adicionada e persistida) e a entidade da mensagem do utilizador, para
    /// construir o DTO final depois do streaming terminar.
    /// </summary>
    public sealed record StreamPreparation(
        Conversation Conversation,
        Message UserMessageEntity,
        MessageResponse PersistedUserMessage
    );

    /// <summary>
    /// Tipo interno privado do use case: representa um chunk de texto bem-sucedido
    /// ou um sinal de erro, nunca ambos. Existe só para permitir o padrão SafelyStream
    /// </summary>
    private sealed record ChunkOrError(
        string? Text,
        Error? Error
    )
    {
        /// <summary>
        /// Cria um chunk de texto bem-sucedido.
        /// </summary>
        public static ChunkOrError Success(string text) =>
            new(text, null);

        /// <summary>
        /// Cria um sinal de erro.
        /// </summary>
        public static ChunkOrError Failure(Error error) =>
            new(null, error);
    }
}
