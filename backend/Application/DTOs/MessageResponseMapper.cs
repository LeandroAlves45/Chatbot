using Domain.Entities;

namespace Application.DTOs;

/// <summary>
/// Centraliza a projeção de Message para evitar URLs construídos de diferente
/// </summary>
public static class MessageResponseMapper
{
    public static MessageResponse ToResponse(Message message) =>
        new(
            Id: message.Id,
            Role: message.Role,
            Content: message.Content,
            ImageUrl: BuildAttachmentUrl(message),
            CreatedAt: message.CreatedAt
        );

    private static string? BuildAttachmentUrl(Message message) =>
        message.AttachmentId is Guid attachmentId
            ? $"/api/conversations/{message.ConversationId}/attachments/{attachmentId}"
            : null;
}
