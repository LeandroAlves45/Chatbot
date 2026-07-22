using Application.Common;
using Application.DTOs;
using Domain.Interfaces;

namespace Application.UseCases;

/// <summary>
/// Devolve páginas cronológicas do histórico sem usar cache por conversa.
/// </summary>
public class GetMessagesUseCase
{
    public const int DefaultPageSize = 50;
    public const int MaxPageSize = 100;

    private readonly IConversationRepository _conversationRepository;

    public GetMessagesUseCase(IConversationRepository conversationRepository)
    {
        _conversationRepository = conversationRepository;
    }

    /// <summary>
    /// Obtém uma página limitada e o cursor necessário para continuar para trás.
    /// </summary>
    public async Task<Result<MessagePageResponse>> ExecuteAsync(
        Guid conversationId,
        MessagePageCursor? before,
        int take = DefaultPageSize,
        CancellationToken cancellationToken = default
    )
    {
        if (!await _conversationRepository.ExistsAsync(conversationId, cancellationToken))
        {
            return Result<MessagePageResponse>.Failure(
                ApplicationErrors.ConversationNotFound
            );
        }

        var pageSize = Math.Clamp(take, 1, MaxPageSize);
        var messages = await _conversationRepository.GetMessagePageAsync(
            conversationId,
            before?.CreatedAt,
            before?.Id,
            pageSize,
            cancellationToken
        );

        var hasMore = messages.Count > pageSize;
        var visible = hasMore ? messages.Skip(1).ToList() : messages.ToList();
        var nextBefore = hasMore
            ? new MessagePageCursor(visible[0].CreatedAt, visible[0].Id)
            : null;

        var response = visible
            .Select(MessageResponseMapper.ToResponse)
            .ToList();

        return Result<MessagePageResponse>.Success(
            new MessagePageResponse(response, nextBefore)
        );
    }
}
