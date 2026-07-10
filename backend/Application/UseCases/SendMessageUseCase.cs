using Application.DTOs;
using Domain.Interfaces;
using Domain.Entities;
using Application.Common;

namespace Application.UseCases;

/// <summary>
/// Envia uma mensagem do utilizador numa conversa existente, obtêm a
/// resposta do Claude e persiste ambas as mensagens na base de dados.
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
    /// Executa o use case
    /// Usa Result<T> para encapsular o resultado do use case
    /// Usa SendMessageResponse como tipo de retorno
    /// </summary>
    public async Task<Result<SendMessageResponse>> ExecuteAsync(
        Guid conversationId,
        SendMessageRequest request,
        CancellationToken cancellationToken = default
    )
    {

        // Verifica se a conversa existe
        var conversation = await _conversationRepository.GetByIdAsync(conversationId, cancellationToken);

        if (conversation is null)
        {
            return Result<SendMessageResponse>.Failure("Conversation not found");
        }

        // Regra de negócio: Adiciona a mensagem do utilizador e retém a referência da entidade criada
        var userMessageEntity = conversation.AddMessage("user", request.Content, request.ImageUrl ?? null);

        // Chama o Claude com o histórico completo (incluindo a mensagem que acabámos de adicionar)
        // Chamada síncrona — aguarda resposta completa, sem streaming
        var assistantReply = await _anthropicService.CallClaudeAsync(conversation.Messages.ToList(), cancellationToken);

        // Adiciona a resposta do assistente e retém a referência da entidade criada
        var assistantMessageEntity = conversation.AddMessage("assistant", assistantReply, null);

        // Persiste as duas novas mensagens numa única gravação
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Mapeamento direto e seguro utilizando as referências explícitas
        var response = new SendMessageResponse(
            UserMessage: new MessageResponse(
                userMessageEntity.Id,
                userMessageEntity.Role,
                userMessageEntity.Content,
                userMessageEntity.ImageUrl,
                userMessageEntity.CreatedAt
            ),
            AssistantMessage: new MessageResponse(
                assistantMessageEntity.Id,
                assistantMessageEntity.Role,
                assistantMessageEntity.Content,
                assistantMessageEntity.ImageUrl,
                assistantMessageEntity.CreatedAt
            )
        );

        return Result<SendMessageResponse>.Success(response);
    }
}