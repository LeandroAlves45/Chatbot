using Application.Abstractions;
using Application.Common;
using Domain.Interfaces;

namespace Application.UseCases;

/// <summary>
/// Apaga uma conversa e todas as suas mensagens (cascading delete)
/// </summary>
public class DeleteConversationUseCase
{
    private readonly IConversationRepository _conversationRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IImageStorageService _imageStorageService;
    private readonly ICacheService _cacheService;

    /// <summary>
    /// Injeta o repositório de conversas e o unit of work
    /// </summary>
    public DeleteConversationUseCase(
        IConversationRepository conversationRepository,
        IUnitOfWork unitOfWork,
        IImageStorageService imageStorageService,
        ICacheService cacheService)
    {
        _conversationRepository = conversationRepository;
        _unitOfWork = unitOfWork;
        _imageStorageService = imageStorageService;
        _cacheService = cacheService;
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
        await _imageStorageService.DeleteConversationImagesAsync(conversationId, cancellationToken);

        // Remove a lista de conversas do cache para forçar a atualização na próxima leitura
        await _cacheService.RemoveAsync(CacheKeys.ConversationsMessages(conversationId), CancellationToken.None);
        await _cacheService.RemoveAsync(CacheKeys.ConversationsList, CancellationToken.None);

        return Result<bool>.Success(true);
    }
}
