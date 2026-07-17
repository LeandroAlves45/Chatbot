using Application.Abstractions;
using Application.Common;
using Application.DTOs;
using Domain.Constants;
using Domain.Interfaces;
using Domain.Entities;
namespace Application.UseCases;

/// <summary>
/// Lista as conversas do utilizador único, usando cache-aside com uma projeção
/// ordenada por recência.
/// </summary>
public class GetConversationsUseCase
{
    private readonly IConversationRepository _conversationRepository;
    private readonly ICacheService _cacheService;

    public GetConversationsUseCase(IConversationRepository conversationRepository, ICacheService cacheService)
    {
        _conversationRepository = conversationRepository;
        _cacheService = cacheService;
    }

    /// <summary>
    /// Usa ConversationResponse como tipo de retorno
    /// </summary>
    public async Task<Result<IReadOnlyList<ConversationResponse>>> ExecuteAsync(
        CancellationToken cancellationToken = default
    )
    {
        // Tenta obter as conversas do cache
        var cached = await _cacheService
            .GetAsync<IReadOnlyList<ConversationResponse>>(
                CacheKeys.ConversationsList, cancellationToken
            );

        if (cached is not null)
            return Result<IReadOnlyList<ConversationResponse>>.Success(cached);

        // Obtém todas as conversas do utilizador
        var conversations = await _conversationRepository.GetAllByUserIdAsync(DefaultUser.Id, cancellationToken);

        // Mapeamento direto e seguro utilizando as referências explícitas
        var response = conversations
            .OrderByDescending(conversation => conversation.UpdatedAt)
            .ThenByDescending(conversation => conversation.Id)
            .Select(conversation => new ConversationResponse(
                Id: conversation.Id,
                Title: conversation.Title,
                CreatedAt: conversation.CreatedAt,
                UpdatedAt: conversation.UpdatedAt
            ))
            .ToList();

        // Armazena o resultado no cache
        await _cacheService.SetAsync(
            CacheKeys.ConversationsList,
            response,
            CacheKeys.ConversationsListTTL,
            cancellationToken
        );

        // Retorna o resultado
        return Result<IReadOnlyList<ConversationResponse>>.Success(response);
    }
}
