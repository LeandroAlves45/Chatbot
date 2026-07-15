using Domain.Interfaces;
using Application.Common;

namespace Application.UseCases;

/// <summary>
/// Apaga uma conversa e todas as suas mensagens (cascading delete)
/// </summary>
public class DeleteConversationUseCase
{
    private readonly IConversationRepository _conversationRepository;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Injeta o repositório de conversas e o unit of work
    /// </summary>
    public DeleteConversationUseCase(IConversationRepository conversationRepository, IUnitOfWork unitOfWork)
    {
        _conversationRepository = conversationRepository;
        _unitOfWork = unitOfWork;
    }

    /// <summary>
    /// Executa o useCase. Devolve Result<bool>  para reaproveitar o padrão
    /// Result<T> do projeto.
    /// </summary>
    public async Task<Result<bool>> ExecuteAsync(
        Guid conversationId,
        CancellationToken cancellationToken = default)
    {
        var conversation = await _conversationRepository.GetByIdAsync(conversationId, cancellationToken);

        // Validações de negócio
        if (conversation is null)
            return Result<bool>.Failure("Conversation not found");

        await _conversationRepository.DeleteAsync(conversation, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }
}
