using Application.Common;
using Domain.Interfaces;

namespace Application.UseCases;

/// <summary>
/// Conteúdo privado devolvido depois da validação de pertença.
/// </summary>
/// <param name="Content">Bytes lidos do storage.</param>
/// <param name="ContentType">MIME type validado e persistido na metadata.</param>
public sealed record AttachmentContentResponse(byte[] Content, string ContentType);

/// <summary>
/// Confirma pertença na base de dados antes de ler o objeto privado.
/// </summary>
public sealed class GetAttachmentContentUseCase
{
    private readonly IAttachmentRepository _attachmentRepository;
    private readonly IImageStorageService _storageService;

    public GetAttachmentContentUseCase(
        IAttachmentRepository attachmentRepository,
        IImageStorageService storageService)
    {
        _attachmentRepository = attachmentRepository;
        _storageService = storageService;
    }

    public async Task<Result<AttachmentContentResponse>> ExecuteAsync(
        Guid conversationId,
        Guid attachmentId,
        CancellationToken cancellationToken = default)
    {
        var attachment = await _attachmentRepository.GetByIdAsync(
            attachmentId,
            cancellationToken);

        if (attachment is null || attachment.ConversationId != conversationId)
            return Result<AttachmentContentResponse>.Failure(ApplicationErrors.AttachmentNotFound);

        var stored = await _storageService.DownloadAsync(
            attachment.StoragePath,
            cancellationToken);

        if (stored is null)
            return Result<AttachmentContentResponse>.Failure(ApplicationErrors.AttachmentNotFound);

        return Result<AttachmentContentResponse>.Success(
            new AttachmentContentResponse(
                stored.Content.ToArray(),
                attachment.ContentType));
    }
}
