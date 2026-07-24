using Application.Common;
using Application.DTOs;
using Domain.Entities;
using Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace Application.UseCases;

/// <summary>
/// Valida o upload, aplica a quota e coordena Storage com a metadata persistida.
/// </summary>
public sealed class UploadAttachmentUseCase
{
    private const long ConversationQuotaInBytes = 50 * 1024 * 1024; // 50 MB

    private readonly IConversationRepository _conversationRepository;
    private readonly IAttachmentRepository _attachmentRepository;
    private readonly IImageContentValidator _contentValidator;
    private readonly IImageStorageService _storageService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<UploadAttachmentUseCase> _logger;

    public UploadAttachmentUseCase(
        IConversationRepository conversationRepository,
        IAttachmentRepository attachmentRepository,
        IImageContentValidator contentValidator,
        IImageStorageService storageService,
        IUnitOfWork unitOfWork,
        ILogger<UploadAttachmentUseCase> logger)
    {
        _conversationRepository = conversationRepository;
        _attachmentRepository = attachmentRepository;
        _contentValidator = contentValidator;
        _storageService = storageService;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<UploadAttachmentResponse>> ExecuteAsync(
        Guid conversationId,
        Stream source,
        string contentType,
        long declaredSize,
        CancellationToken cancellationToken = default)
    {
        var conversation = await _conversationRepository.GetByIdAsync(
            conversationId,
            cancellationToken);

        if (conversation is null)
            return Result<UploadAttachmentResponse>.Failure(ApplicationErrors.ConversationNotFound);

        var currentSize = await _attachmentRepository.GetTotalSizeAsync(
            conversationId,
            cancellationToken);

        if (declaredSize > ConversationQuotaInBytes - currentSize)
            return Result<UploadAttachmentResponse>.Failure(ApplicationErrors.UploadQuotaExceeded);

        byte[] content;
        try
        {
            content = await _contentValidator.ReadAndValidateAsync(
                source,
                contentType,
                declaredSize,
                cancellationToken);
        }
        catch (ArgumentException)
        {
            return Result<UploadAttachmentResponse>.Failure(ApplicationErrors.InvalidAttachment);
        }

        var attachmentId = Guid.NewGuid();
        var extension = MapExtension(contentType);
        var storagePath = $"{conversationId:N}/{attachmentId:N}{extension}";

        await _storageService.SaveAsync(
            storagePath,
            content,
            contentType,
            cancellationToken);

        var attachment = new Attachment
        {
            Id = attachmentId,
            ConversationId = conversationId,
            StoragePath = storagePath,
            ContentType = contentType,
            SizeInBytes = content.LongLength,
            CreatedAt = DateTime.UtcNow
        };

        _attachmentRepository.Add(attachment);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            try
            {
                // A compensação não herda o cancelamento do pedido porque o objeto já existe.
                await _storageService.DeleteAsync(storagePath, CancellationToken.None);
            }
            catch (Exception cleanupException)
            {
                // A falha de compensação é registada sem substituir a exceção original
                _logger.LogWarning(
                    cleanupException,
                    "Could not compensate upload {AttachmentId}",
                    attachmentId);
            }
            throw;
        }

        var imageUrl = $"/api/conversations/{conversationId}/attachments/{attachmentId}";

        return Result<UploadAttachmentResponse>.Success(new UploadAttachmentResponse(
            attachmentId,
            imageUrl));
    }

    private static string MapExtension(string contentType) =>
        contentType switch
        {
            "image/jpeg" => ".jpg",
            "image/png" => ".png",
            "image/gif" => ".gif",
            "image/webp" => ".webp",
            _ => throw new ArgumentException("Unsupported image type")
        };
}
