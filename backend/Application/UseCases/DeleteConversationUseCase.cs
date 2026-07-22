using Application.Abstractions;
using Application.Common;
using Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace Application.UseCases;

/// <summary>
/// Elimina uma conversa e coordena a limpeza best effort dos objetos externos.
/// </summary>
public class DeleteConversationUseCase
{
    private readonly IConversationRepository _conversationRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IImageStorageService _imageStorageService;
    private readonly ICacheService _cacheService;
    private readonly IAttachmentRepository _attachmentRepository;
    private readonly ILogger<DeleteConversationUseCase> _logger;

    public DeleteConversationUseCase(
        IConversationRepository conversationRepository,
        IUnitOfWork unitOfWork,
        IImageStorageService imageStorageService,
        ICacheService cacheService,
        IAttachmentRepository attachmentRepository,
        ILogger<DeleteConversationUseCase> logger)
    {
        _conversationRepository = conversationRepository;
        _unitOfWork = unitOfWork;
        _imageStorageService = imageStorageService;
        _cacheService = cacheService;
        _attachmentRepository = attachmentRepository;
        _logger = logger;
    }

    /// <summary>
    /// Confirma a eliminação relacional antes de remover os objetos do Storage.
    /// </summary>
    public async Task<Result<bool>> ExecuteAsync(
        Guid conversationId,
        CancellationToken cancellationToken = default)
    {
        var conversation = await _conversationRepository.GetByIdAsync(
            conversationId,
            cancellationToken);

        if (conversation is null)
            return Result<bool>.Failure(ApplicationErrors.ConversationNotFound);

        // Os caminhos são preservados porque a cascade elimina a metadata necessária à limpeza externa.
        var attachments = await _attachmentRepository.GetByConversationIdAsync(
            conversationId,
            cancellationToken);

        await _conversationRepository.DeleteAsync(conversation, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _cacheService.RemoveAsync(
            CacheKeys.ConversationsList,
            CancellationToken.None);

        foreach (var attachment in attachments)
        {
            try
            {
                await _imageStorageService.DeleteAsync(
                    attachment.StoragePath,
                    CancellationToken.None);
            }
            catch (Exception exception)
            {
                _logger.LogWarning(
                    exception,
                    "Could not remove attachment {AttachmentId} after conversation deletion",
                    attachment.Id);
            }
        }

        return Result<bool>.Success(true);
    }
}
