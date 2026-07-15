using Application.DTOs;
using Application.Common;
using Domain.Interfaces;
using Domain.Entities;

namespace Application.UseCases;

/// <summary>
/// Renomeia uma conversa existente
/// </summary>
public class RenameConversationUseCase
{
    private readonly IConversationRepository _conversationRepository;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Injeta o repositório de conversas e o unit of work
    /// </summary>
    public RenameConversationUseCase(IConversationRepository conversationRepository, IUnitOfWork unitOfWork)
    {
        _conversationRepository = conversationRepository;
        _unitOfWork = unitOfWork;
    }

    /// <summary>
    /// Executa o useCase
    /// Usa Result<T> para encapsular o resultado do use case.
    /// Usa ConversationResponse como tipo de retorno.
    /// </summary>
    public async Task<Result<ConversationResponse>> ExecuteAsync(
        Guid conversationId,
        RenameConversationRequest request,
        CancellationToken cancellationToken = default)
    {
        var conversation = await _conversationRepository.GetByIdAsync(conversationId, cancellationToken);

        // Validações de negócio
        if (conversation is null)
            return Result<ConversationResponse>.Failure("Conversation not found");

        try
        {
            // A validação de invariante (título vazio, tamanho máx.) vive dentro
            // da entidade. Aqui só se traduz a exceção de domínio (ArgumentException)
            // num Result de falha, sem usar exceções como fluxo de controlo normal
            // daqui para cima.
            conversation.Rename(request.Title);
        }
        catch (ArgumentException ex)
        {
            return Result<ConversationResponse>.Failure(ex.Message);
        }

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
