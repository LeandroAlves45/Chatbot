namespace Application.DTOs;

/// <summary>
/// Dados de entrada para criar uma nova conversa
/// </summary>
public record CreateConversationRequest(string Title);

/// <summary>
/// Dados de saída para uma conversa
/// </summary>
public record ConversationResponse(Guid Id, string Title, DateTime CreatedAt, DateTime UpdatedAt);

/// <summary>
/// Dados de entrada para enviar uma mensagem para a conversa
/// </summary>
public record SendMessageRequest(string Content, string? ImageUrl);

/// <summary>
/// Uma mensagem individual, para listagem de histórico
/// </summary>
public record MessageResponse(
    Guid Id,
    string Role,
    string Content,
    string? ImageUrl,
    DateTime CreatedAt
);

/// <summary>
/// Resultado do envio de uma mensagem: a mensagem do utilizador e a resposta do Claude
/// </summary>
public record SendMessageResponse(MessageResponse UserMessage, MessageResponse AssistantMessage);

/// <summary>
/// Dados de entrada para renomear uma conversa existente
/// </summary>
public record RenameConversationRequest(string Title);