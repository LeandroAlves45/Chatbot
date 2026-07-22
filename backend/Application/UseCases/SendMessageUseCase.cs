using System.Runtime.CompilerServices;
using System.Text;
using Application.Abstractions;
using Application.Common;
using Application.DTOs;
using Domain.Entities;
using Domain.Interfaces;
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

        var conversation = await _conversationRepository.GetByIdWithMessagesAsync(
            conversationId,
            cancellationToken
        );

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
                return Result<StreamPreparation>.Failure(ApplicationErrors.AttachmentNotFound);
        }

        var userMessage = conversation.AddMessage("user", request.Content, attachment?.Id);

        // A navegação é necessária para o pedido multimodal desta mesma operação.
        userMessage.Attachment = attachment;

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await InvalidateConversationListAsync();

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
        var orderedHistory = ConversationContextPolicy.SelectRecent(
            preparation.Conversation.Messages
        );

        var accumulatedContent = new StringBuilder();

        await foreach (var item in SafelyStream(
            preparation.Conversation.Id,
            orderedHistory,
            cancellationToken))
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

        var assistantMessage = preparation.Conversation.AddMessage(
            "assistant",
            assistantContent,
            null
        );

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await InvalidateConversationListAsync();

        yield return StreamEvent<SendMessageResponse>.Done(
            new SendMessageResponse(
                UserMessage: MessageResponseMapper.ToResponse(preparation.UserMessageEntity),
                AssistantMessage: MessageResponseMapper.ToResponse(assistantMessage)
            )
        );
    }

    /// <summary>
    /// Converte falhas inesperadas do fornecedor num resultado seguro do stream,
    /// preservando o cancelamento cooperativo como cancelamento real.
    /// </summary>
    private async IAsyncEnumerable<ChunkOrError> SafelyStream(
        Guid conversationId,
        IReadOnlyList<Message> messages,
        [EnumeratorCancellation] CancellationToken cancellationToken = default
    )
    {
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
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Anthropic streaming failed for conversation {ConversationId}.",
                    conversationId
                );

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

    private Task InvalidateConversationListAsync() =>
        _cacheService.RemoveAsync(
            CacheKeys.ConversationsList,
            CancellationToken.None
        );

    /// <summary>
    /// Estado persistido necessário para iniciar o streaming sem repetir a preparação.
    /// </summary>
    /// <param name="Conversation">Conversa tracked com o histórico carregado.</param>
    /// <param name="UserMessageEntity">Mensagem do utilizador já persistida.</param>
    /// <param name="PersistedUserMessage">Representação pública usada em eventos de erro.</param>
    public sealed record StreamPreparation(
        Conversation Conversation,
        Message UserMessageEntity,
        MessageResponse PersistedUserMessage
    );

    private sealed record ChunkOrError(
        string? Text,
        Error? Error
    )
    {
        public static ChunkOrError Success(string text) =>
            new(text, null);

        public static ChunkOrError Failure(Error error) =>
            new(null, error);
    }
}
