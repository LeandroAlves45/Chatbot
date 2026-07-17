using Application.Abstractions;
using Application.Common;
using Application.DTOs;
using Domain.Interfaces;

namespace Application.UseCases;

/// <summary>
/// Obtêm o histórico de mensagens de uma conversa específica, por ordem cronológica.
/// </summary>
public class GetMessagesUseCase
{
    private readonly IConversationRepository _conversationRepository;
    private readonly ICacheService _cacheService;

    public GetMessagesUseCase(
        IConversationRepository conversationRepository,
        ICacheService cacheService
    )
    {
        _conversationRepository = conversationRepository;
        _cacheService = cacheService;
    }

    /// <summary>
    /// Usa MessageResponse como tipo de retorno
    /// </summary>
    public async Task<Result<IReadOnlyList<MessageResponse>>> ExecuteAsync(
        Guid conversationId,
        CancellationToken cancellationToken = default
    )
    {
        // Tenta obter as mensagens do cache
        var key = CacheKeys.ConversationsMessages(conversationId);
        var cached = await _cacheService
            .GetAsync<IReadOnlyList<MessageResponse>>(key, cancellationToken);

        if (cached is not null)
            return Result<IReadOnlyList<MessageResponse>>.Success(cached);

        // Obtém a conversa
        var conversation = await _conversationRepository.GetByIdWithMessagesAsync(conversationId, cancellationToken);

        // Verifica se a conversa existe
        if (conversation is null)
        {
            return Result<IReadOnlyList<MessageResponse>>.Failure("Conversation not found");
        }

        var response = conversation.Messages
            .OrderBy(message => message.CreatedAt)
            .ThenBy(message => message.Id) // Ordena por CreatedAt e depois por Id para garantir ordem consistente
            .Select(message => new MessageResponse(
                Id: message.Id,
                Role: message.Role,
                Content: message.Content,
                ImageUrl: message.ImageUrl,
                CreatedAt: message.CreatedAt
            ))
            .ToList();

        // Armazena o resultado no cache
        await _cacheService.SetAsync(
            key,
            response,
            CacheKeys.ConversationsMessagesTTL,
            cancellationToken
        );

        // Retorna o resultado
        return Result<IReadOnlyList<MessageResponse>>.Success(response);
    }
}
