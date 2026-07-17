using Application.Abstractions;
using Application.Common;
using Application.DTOs;
using Domain.Entities;
using Domain.Interfaces;
using System.Runtime.CompilerServices;
using System.Text;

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

    /// <summary>
    /// Injeta os repositórios e serviços via DI
    /// </summary>
    public SendMessageUseCase(
        IConversationRepository conversationRepository,
        IAnthropicService anthropicService,
        IUnitOfWork unitOfWork,
        ICacheService cacheService
    )
    {
        _conversationRepository = conversationRepository;
        _anthropicService = anthropicService;
        _unitOfWork = unitOfWork;
        _cacheService = cacheService;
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
            return Result<StreamPreparation>.Failure("Conversation not found");
        }

        // Regra de negócio: Adiciona a mensagem do utilizador e retém a referência da entidade criada
        var userMessageEntity = conversation.AddMessage("user", request.Content, request.ImageUrl);

        // Persiste JÁ a mensagem do utilizador —> garante que a mensagem não se perde se o streaming falhar depois
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // A escrita já foi confirmada. A invalidação não deve ser abandonada
        // apenas porque o cliente deixou de aguardar pela resposta.
        await InvalidateConversationReadsAsync(conversationId, cancellationToken);

        var preparation = new StreamPreparation(conversation, userMessageEntity);

        return Result<StreamPreparation>.Success(preparation);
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
        await foreach (var item in SafelyStream(orderedHistory, cancellationToken))
        {
            if (item.IsError)
            {
                var failureMessage = item.ErrorMessage ?? "Failure to communicate with Claude";
                yield return StreamEvent<SendMessageResponse>.Error(failureMessage);
                yield break;
            }
            accumulatedContent.Append(item.Text);
            yield return StreamEvent<SendMessageResponse>.Chunk(item.Text!);
        }

        // Chegou aqui só se o streaming terminou sem erro (não passou pelo "yield break" acima)
        var assistantMessageEntity = preparation.Conversation.AddMessage(
            "assistant",
            accumulatedContent.ToString(),
            null
        );

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // A segunda escrita volta a alterar as mensagens e o UpdatedAt.
        // A invalidação tem de acontecer antes de emitir o evento terminal.
        await InvalidateConversationReadsAsync(
            preparation.Conversation.Id,
            cancellationToken
        );

        var response = new SendMessageResponse(
            UserMessage: ToMessageResponse(preparation.UserMessageEntity),
            AssistantMessage: ToMessageResponse(assistantMessageEntity)
        );
        yield return StreamEvent<SendMessageResponse>.Done(response);
    }

    // ─────────────────────────────────────────────
    // Helpers privados do módulo
    // ─────────────────────────────────────────────

    /// <summary>
    ///  Converte falhas inesperadas do fornecedor num resultado seguro do stream,
    /// preservando o cancelamento cooperativo como cancelamento real.
    /// </summary>
    private async IAsyncEnumerable<ChunkOrError> SafelyStream(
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
            string? errorMessage = null;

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
            catch (Exception)
            {
                // Detalhes internos do SDK não podem atravessar a boundary.
                errorMessage = "Failure to communicate with Claude";
                hasNext = false;
            }

            if (errorMessage is not null)
            {
                yield return ChunkOrError.Error(errorMessage);
                yield break;
            }

            if (!hasNext)
                yield break;

            yield return ChunkOrError.Success(enumerator.Current);
        }
    }

    /// <summary>
    /// Converte uma entidade persistida no contrato público de mensagem.
    /// </summary>
    private static MessageResponse ToMessageResponse(Message message
    ) => new(
        Id: message.Id,
        Role: message.Role,
        Content: message.Content,
        ImageUrl: message.ImageUrl,
        CreatedAt: message.CreatedAt
    );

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
        Message UserMessageEntity
    );

    /// <summary>
    /// Tipo interno privado do use case: representa um chunk de texto bem-sucedido
    /// ou um sinal de erro, nunca ambos. Existe só para permitir o padrão SafelyStream
    /// </summary>
    private sealed record ChunkOrError(
        string? Text,
        bool IsError,
        string? ErrorMessage
    )
    {
        /// <summary>
        /// Cria um chunk de texto bem-sucedido.
        /// </summary>
        public static ChunkOrError Success(string text) => new(Text: text, IsError: false, ErrorMessage: null);

        /// <summary>
        /// Cria um sinal de erro.
        /// </summary>
        public static ChunkOrError Error(string message) => new(Text: null, IsError: true, ErrorMessage: message);
    }
}
