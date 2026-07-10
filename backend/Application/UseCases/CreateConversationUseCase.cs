using Application.DTOs;
using Domain.Interfaces;
using Domain.Entities;
using Domain.Constants;
using Application.Common;

namespace Application.UseCases;

/// <summary>
/// Criar uma nova conversa para o utilizador do MVP (DefaultUser.Id).
/// </summary>
public class CreateConversationUseCase
{
    private readonly IConversationRepository _conversationRepository;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Injeta o repositório de conversas e o Unit of Work via DI
    /// </summary>
    public CreateConversationUseCase(IConversationRepository conversationRepository, IUnitOfWork unitOfWork)
    {
        _conversationRepository = conversationRepository;
        _unitOfWork = unitOfWork;
    }

    /// <summary>
    /// Executa o use case
    /// Usa Result<T> para encapsular o resultado do use case
    /// Usa ConversionResponse como tipo de retorno
    /// </summary>
    public async Task<Result<ConversationResponse>> ExecuteAsync(
        CreateConversationRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var conversation = new Conversation
        {
            Id = Guid.NewGuid(),
            UserId = DefaultUser.Id,
            Title = request.Title,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _conversationRepository.Add(conversation);

        // Persiste as alterações através da abstração do Unit of Work
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var response = new ConversationResponse(
            conversation.Id,
            conversation.Title,
            conversation.CreatedAt,
            conversation.UpdatedAt
        );

        return Result<ConversationResponse>.Success(response);
    }
}