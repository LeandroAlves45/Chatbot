using Application.DTOs;
using Domain.Interfaces;
using Domain.Entities;
using Application.Common;
using Domain.Constants;

namespace Application.UseCases;

/// <summary>
/// Lista todas as conversas do utilizador do MVP, mais recentes primeiro.
/// </summary>
public class GetConversationsUseCase
{
    private readonly IConversationRepository _conversationRepository;

    public GetConversationsUseCase(IConversationRepository conversationRepository)
    {
        _conversationRepository = conversationRepository;
    }

    /// <summary>
    /// Usa ConversationResponse como tipo de retorno
    /// </summary>
    public async Task<Result<IReadOnlyList<ConversationResponse>>> ExecuteAsync(
        CancellationToken cancellationToken = default
    )
    {
        // Obtém todas as conversas do utilizador
        var conversations = await _conversationRepository.GetAllByUserIdAsync(DefaultUser.Id, cancellationToken);

        // Mapeamento direto e seguro utilizando as referências explícitas
        var response = conversations
            .Select(c => new ConversationResponse(
                Id: c.Id,
                Title: c.Title,
                CreatedAt: c.CreatedAt,
                UpdatedAt: c.UpdatedAt
            ))
            .ToList();

        // Retorna o resultado
        return Result<IReadOnlyList<ConversationResponse>>.Success(response);
    }
}