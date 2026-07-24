namespace Application.DTOs;

/// <summary>
/// Pedido para criar uma conversa com um título validado.
/// </summary>
/// <param name="Title">Título apresentado na lista de conversas.</param>
public record CreateConversationRequest(string Title);

/// <summary>
/// Representação pública de uma conversa.
/// </summary>
/// <param name="Id">Identificador da conversa.</param>
/// <param name="Title">Título atual.</param>
/// <param name="CreatedAt">Instante UTC de criação.</param>
/// <param name="UpdatedAt">Instante UTC da última alteração.</param>
public record ConversationResponse(
    Guid Id,
    string Title,
    DateTime CreatedAt,
    DateTime UpdatedAt
);

/// <summary>
/// Conteúdo textual e identificador de um anexo previamente carregado.
/// </summary>
/// <param name="Content">Prompt textual, que pode ser vazio quando existe anexo.</param>
/// <param name="AttachmentId">Identificador opaco de um anexo disponível na conversa.</param>
public record SendMessageRequest(string Content, Guid? AttachmentId);

/// <summary>
/// Mensagem persistida devolvida ao cliente.
/// </summary>
/// <param name="Id">Identificador da mensagem.</param>
/// <param name="Role">Autor lógico: user ou assistant.</param>
/// <param name="Content">Conteúdo textual, que pode ser vazio numa mensagem com imagem.</param>
/// <param name="ImageUrl">Endpoint autenticado da imagem, quando existe.</param>
/// <param name="CreatedAt">Instante UTC de criação.</param>
public record MessageResponse(
    Guid Id,
    string Role,
    string Content,
    string? ImageUrl,
    DateTime CreatedAt
);

/// <summary>
/// Resultado terminal de uma troca concluída com o modelo.
/// </summary>
/// <param name="UserMessage">Mensagem do utilizador já persistida.</param>
/// <param name="AssistantMessage">Resposta do assistente já persistida.</param>
public record SendMessageResponse(MessageResponse UserMessage, MessageResponse AssistantMessage);

/// <summary>
/// Pedido para alterar o título de uma conversa.
/// </summary>
/// <param name="Title">Novo título sujeito às regras de Domain.</param>
public record RenameConversationRequest(string Title);

/// <summary>
/// Referência opaca devolvida após um upload validado.
/// </summary>
/// <param name="AttachmentId">Identificador usado no envio da mensagem.</param>
/// <param name="ImageUrl">Endpoint autenticado usado apenas para apresentação.</param>
public record UploadAttachmentResponse(Guid AttachmentId, string ImageUrl);

/// <summary>
/// Página cronológica de mensagens com cursor para carregar registos anteriores.
/// </summary>
/// <param name="Items">Mensagens da página em ordem cronológica.</param>
/// <param name="NextBefore">Cursor da página anterior, ou null quando não existem mais mensagens.</param>
public sealed record MessagePageResponse(
    IReadOnlyList<MessageResponse> Items,
    MessagePageCursor? NextBefore
);

/// <summary>
/// Cursor estável composto pelos mesmos campos usados na ordenação da query.
/// </summary>
/// <param name="CreatedAt">Instante UTC da primeira mensagem visível na página atual.</param>
/// <param name="Id">Identificador usado para desempatar mensagens com o mesmo instante.</param>
public sealed record MessagePageCursor(
    DateTime CreatedAt,
    Guid Id
);
