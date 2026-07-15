using Application.DTOs;
using Application.Common;
using Domain.Interfaces;
using Domain.Entities;
using System.Runtime.CompilerServices;
using System.Text;

namespace Application.UseCases;

/// <summary>
/// Envia uma mensagem do utilizador numa conversa existente e transmite a
/// resposta do Claude em streaming (token a token), persistindo a mensagem
/// do assistant apenas quando o streaming termina com sucesso.
/// </summary>
public class SendMessageUseCase
{
    private readonly IConversationRepository _conversationRepository;
    private readonly IAnthropicService _anthropicService;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Injeta os repositórios e serviços via DI
    /// </summary>
    public SendMessageUseCase(
        IConversationRepository conversationRepository,
        IAnthropicService anthropicService,
        IUnitOfWork unitOfWork
    )
    {
        _conversationRepository = conversationRepository;
        _anthropicService = anthropicService;
        _unitOfWork = unitOfWork;
    }

    /// <summary>
    /// Fase 1: valida que a conversa existe e persiste a mensagem do utilizador.
    /// Devolve Result<T> porque é uma operação atómica com um único desfecho
    /// — exatamente o caso de uso para o qual Result<T> foi desenhado.
    /// </summary>
    public async Task<Result<StreamPreparation>> PrepareAsync(
        Guid conversationId,
        SendMessageRequest request,
        CancellationToken cancellationToken = default
    )
    {

        // Verifica se a conversa existe
        var conversation = await _conversationRepository.GetByIdAsync(conversationId, cancellationToken);

        if (conversation is null)
        {
            return Result<StreamPreparation>.Failure("Conversation not found");
        }

        // Regra de negócio: Adiciona a mensagem do utilizador e retém a referência da entidade criada
        var userMessageEntity = conversation.AddMessage("user", request.Content, request.ImageUrl ?? null);

        // Persiste JÁ a mensagem do utilizador —> garante que a mensagem não se perde se o streaming falhar depois
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<StreamPreparation>.Success(new StreamPreparation(conversation, userMessageEntity));
    }

    /// <summary>
    /// Fase 2: transmite a resposta do Claude em streaming, acumulando o texto
    /// e persistindo a mensagem do assistant apenas quando o streaming termina
    /// com sucesso. Não devolve Result<T> porque representa uma sequência de
    /// acontecimentos ao longo do tempo, não um resultado único.
    /// </summary>
    public async IAsyncEnumerable<StreamEvent<SendMessageResponse>> StreamAssistantReplyAsync(
        StreamPreparation preparation,
        [EnumeratorCancellation] CancellationToken cancellationToken = default
    )
    {
        var accumulated = new StringBuilder();
        var streamFailed = false;
        var failureMessage = string.Empty;

        // SafelyStream: o C# não permite "yield return"
        // dentro de um try/catch que tenha catch — só dentro de try/finally.
        // Como StreamClaudeAsync pode lançar exceção a meio da iteração,
        // envolvemos cada chunk num pequeno wrapper que apanha a exceção e
        // transforma-a num "sinal de falha" dentro da própria sequência,
        // em vez de deixar a exceção atravessar este método onde há yield.
        await foreach (var item in SafelyStream(preparation.Conversation.Messages.ToList(), cancellationToken))
        {
            if (item.IsError)
            {
                streamFailed = true;
                failureMessage = item.ErrorMessage ?? "Failure to communicate with Claude";
                yield return StreamEvent<SendMessageResponse>.Error(failureMessage);
                yield break;
            }
            accumulated.Append(item.Text);
            yield return StreamEvent<SendMessageResponse>.Chunk(item.Text!);
        }

        // Chegou aqui só se o streaming terminou sem erro (não passou pelo "yield break" acima)
        if (!streamFailed)
        {
            var assistantMessageEntity = preparation.Conversation.AddMessage(
                "assistant",
                accumulated.ToString(),
                null
            );
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var response = new SendMessageResponse(
                UserMessage: new MessageResponse(
                    preparation.UserMessageEntity.Id,
                    preparation.UserMessageEntity.Role,
                    preparation.UserMessageEntity.Content,
                    preparation.UserMessageEntity.ImageUrl,
                    preparation.UserMessageEntity.CreatedAt
                ),
                AssistantMessage: new MessageResponse(
                    assistantMessageEntity.Id,
                    assistantMessageEntity.Role,
                    assistantMessageEntity.Content,
                    assistantMessageEntity.ImageUrl,
                    assistantMessageEntity.CreatedAt
                )
            );
            yield return StreamEvent<SendMessageResponse>.Done(response);
        }
    }

    // ─────────────────────────────────────────────
    // Helpers privados do módulo
    // ─────────────────────────────────────────────

    /// <summary>
    /// Envolve a iteração de IAnthropicService.StreamClaudeAsync, convertendo
    /// uma exceção a meio do stream num item "de erro" da própria sequência,
    /// em vez de deixar a exceção propagar para dentro de um bloco com yield.
    /// </summary>
    private async IAsyncEnumerable<ChunkOrError> SafelyStream(
        IReadOnlyList<Message> messages,
        [EnumeratorCancellation] CancellationToken cancellationToken = default
    )
    {
        // O enumerator do SDK detém a resposta HTTP/stream subjacente e tem de ser
        // libertado mesmo em erro, cancelamento ou yield break.
        await using var enumerator = _anthropicService.StreamClaudeAsync(
            messages,
            cancellationToken
        ).GetAsyncEnumerator(cancellationToken);

        while (true)
        {
            bool hasNext;
            string? errorMessage = null;
            var wasCancelled = false;

            try
            {
                hasNext = await enumerator.MoveNextAsync();
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // Desligar o cliente é cancelamento cooperativo, não uma falha do Claude.
                wasCancelled = true;
                hasNext = false;
            }
            catch (Exception)
            {
                // Não expor detalhes internos do SDK.
                errorMessage = "Failure to communicate with Claude";
                hasNext = false;
            }

            if (wasCancelled)
                yield break;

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
    /// (ver nota acima sobre a restrição de yield dentro de try/catch).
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
        public static ChunkOrError Success(string text) => new(text, false, null);

        /// <summary>
        /// Cria um sinal de erro.
        /// </summary>
        public static ChunkOrError Error(string message) => new(null, true, message);
    }
}
