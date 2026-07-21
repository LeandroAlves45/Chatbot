namespace Application.Common;

/// <summary>
/// Categoriza uma falha esperada para que a WebApi escolha o status HTTP sem comparar texto.
/// </summary>
public enum ErrorType
{
    /// <summary>
    /// Erro de validação de dados.
    /// </summary>
    Validation,

    /// <summary>
    /// NotFound é um erro de validação de dados, mas que indica que o recurso não foi encontrado.
    /// </summary>
    NotFound,

    /// <summary>
    /// Conflict é um erro de validação de dados, mas que indica que o recurso já existe.
    /// </summary>
    Conflict,

    /// <summary>
    /// TooManyRequests é um erro de validação de dados,
    /// mas que indica que o recurso está sendo acessado com muita frequência.
    /// </summary>
    TooManyRequests,

    /// <summary>
    /// Upstream é um erro de validação de dados,
    /// mas que indica que o recurso depende de outro recurso que não está disponível.
    /// </summary>
    Upstream,

    /// <summary>
    /// Unavailable é um erro de validação de dados,
    /// mas que indica que o recurso não está disponível no momento.
    /// </summary>
    Unavailable,
}

/// <summary>
/// Contrato estável de erro entre Application e WebApi.
/// </summary>
/// <param name="Code">Código estável usado por HTTP, SSE e frontend.</param>
/// <param name="Message">Mensagem segura que não contém detalhes internos.</param>
/// <param name="Type">Categoria usada para mapear o status HTTP.</param>
public sealed record Error(string Code, string Message, ErrorType Type);

/// <summary>
/// Catálogo central de falhas esperadas da aplicação.
/// </summary>
public static class ApplicationErrors
{
    public static readonly Error ConversationNotFound = new(
        "conversation_not_found",
        "Conversation not found.",
        ErrorType.NotFound
    );

    public static readonly Error AttachmentNotFound = new(
        "attachment_not_found",
        "Attachment not found.",
        ErrorType.NotFound
    );

    public static readonly Error AttachmentAlreadyUsed = new(
        "attachment_already_used",
        "Attachment is already associated with a message.",
        ErrorType.Conflict
    );

    public static readonly Error EmptyAssistantResponse = new(
        "empty_assistant_response",
        "Claude returned an empty response.",
        ErrorType.Upstream
    );

    public static readonly Error UpstreamFailure = new(
        "upstream_failure",
        "Failure to communicate with Claude",
        ErrorType.Upstream
    );

    public static readonly Error UploadQuotaExceeded = new(
        "upload_quota_exceeded",
        "The attachment quota for this conversation was exceeded",
        ErrorType.Validation
    );

    public static readonly Error InvalidAttachment = new(
        "invalid_attachment",
        "The attachment is not a valid supported image",
        ErrorType.Validation
    );

    public static readonly Error InvalidConversationTitle = new(
        "invalid_conversation_title",
        "The conversation title is invalid",
        ErrorType.Validation
    );
}
