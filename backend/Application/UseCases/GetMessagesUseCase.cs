using Application.DTOs;
using Domain.Interfaces;
using Domain.Entities;
using Application.Common;

namespace Application.UseCases;

/// <summary>
/// Obtêm o histórico de mensagens de uma conversa específica, por ordem cronológica.
/// </summary>
public class GetMessagesUseCase
{
    private readonly IConversationRepository _conversationRepository;
    private readonly IMessageRepository _messageRepository;

    public GetMessagesUseCase(
        IConversationRepository conversationRepository,
        IMessageRepository messageRepository
    )
    {
        _conversationRepository = conversationRepository;
        _messageRepository = messageRepository;
    }

    /// <summary>
    /// Usa MessageResponse como tipo de retorno
    /// </summary>
    public async Task<Result<IReadOnlyList<MessageResponse>>> ExecuteAsync(
        Guid conversationId,
        CancellationToken cancellationToken = default
    )
    {
        // Obtém a conversa
        var conversation = await _conversationRepository.GetByIdAsync(conversationId, cancellationToken);

        // Verifica se a conversa existe
        if (conversation is null)
        {
            return Result<IReadOnlyList<MessageResponse>>.Failure("Conversation not found");
        }

        var messages = await _messageRepository.GetByConversationIdAsync(conversationId, cancellationToken);

        var response = messages
            .Select(m => new MessageResponse(
                Id: m.Id,
                Role: m.Role,
                Content: m.Content,
                ImageUrl: m.ImageUrl,
                CreatedAt: m.CreatedAt
            ))
            .ToList();

        // Retorna o resultado
        return Result<IReadOnlyList<MessageResponse>>.Success(response);
    }
}