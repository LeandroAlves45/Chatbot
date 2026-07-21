using Application.Abstractions;
using Application.Common;
using Domain.Interfaces;
using Microsoft.Extensions.Logging;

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
    private readonly IAttachmentRepository _attachmentRepository;
    private readonly ILogger<DeleteConversationUseCase> _logger;

    /// <summary>
    /// Injeta o repositório de conversas e o unit of work
    /// </summary>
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
    /// Executa o useCase. Devolve Result<bool>  para reaproveitar o padrão
    /// Result<T> do projeto.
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

        // Os paths têm de ser lidos antes do commit, porque a cascade elimina a metadata.
        var attachments = await _attachmentRepository.GetByConversationIdAsync(
            conversationId,
            cancellationToken);

        await _conversationRepository.DeleteAsync(conversation, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // A base de dados já foi alterada, portanto a invalidação não depende do pedido HTTP.
        await _cacheService.RemoveAsync(
            CacheKeys.ConversationsMessages(conversationId),
            CancellationToken.None);

        await _cacheService.RemoveAsync(
            CacheKeys.ConversationsList,
            CancellationToken.None);

        foreach (var attachment in attachments)
        {
            try
            {
                // O commit já aconteceu. A limpeza externa não depende do pedido continuar ligado.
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
