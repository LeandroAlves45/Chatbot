using Application.Common;
using Application.DTOs;
using Application.UseCases;
using Domain.Interfaces;
using WebApi.Filters;
using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;

namespace WebApi.Endpoints;

/// <summary>
/// Registo dos endpoints relacionados com as conversas.
/// </summary>
public static class ConversationEndpoints
{
    /// <summary>
    /// Mapeia as rotas de conversas na aplicação.
    /// </summary>
    public static void MapConversationEndpoints(this WebApplication app)
    {
        var group = app
            .MapGroup("/api/conversations")
            .RequireAuthorization("AllowedUser"); // Os endpoints de conversas requerem autenticação

        // POST /api/conversations
        group.MapPost("/", async (
            CreateConversationRequest request,
            CreateConversationUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var result = await useCase.ExecuteAsync(request, cancellationToken);
            return result.IsSuccess
                ? Results.Created($"/api/conversations/{result.Value.Id}", result.Value)
                : Results.BadRequest(new { error = result.ErrorMessage });
        })
        .AddEndpointFilter<ValidationFilter<CreateConversationRequest>>();

        // GET /api/conversations
        group.MapGet("/", async (
            GetConversationsUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var result = await useCase.ExecuteAsync(cancellationToken);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.ErrorMessage);
        });

        // GET /api/conversations/{id}/messages
        group.MapGet("/{id:guid}/messages", async (
            Guid id,
            GetMessagesUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var result = await useCase.ExecuteAsync(id, cancellationToken);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.NotFound(new { error = result.ErrorMessage });
        });

        // POST /api/conversations/{id}/messages
        group.MapPost("/{id:guid}/messages", async (
            Guid id,
            SendMessageRequest request,
            SendMessageUseCase useCase,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            // Fase 1: preparação. Ainda é JSON normal — se falhar, devolvemos
            // 404 como sempre, SEM termos escrito nenhum header de streaming ainda.
            var preparationResult = await useCase.PrepareAsync(id, request, cancellationToken);

            if (!preparationResult.IsSuccess)
            {
                return Results.NotFound(new { error = preparationResult.ErrorMessage });
            }

            var preparation = preparationResult.Value;

            var persistedUserMessage = new MessageResponse(
                Id: preparation.UserMessageEntity.Id,
                Role: preparation.UserMessageEntity.Role,
                Content: preparation.UserMessageEntity.Content,
                ImageUrl: preparation.UserMessageEntity.ImageUrl,
                CreatedAt: preparation.UserMessageEntity.CreatedAt
            );

            // Fase 2: a partir daqui, sabemos que vamos streamar.
            // O result nativo define Content-Type, cache headers, buffering e flush.
            // "no" significa que evita buffering em proxies que o reconheçam.
            httpContext.Response.Headers["X-Accel-Buffering"] = "no";

            var sseEvents = ToSseStreamAsync(
                useCase.StreamAssistantReplyAsync(
                    preparation,
                    cancellationToken
                ),
                persistedUserMessage,
                cancellationToken
            );

            return TypedResults.ServerSentEvents(sseEvents);
        })
        .AddEndpointFilter<ValidationFilter<SendMessageRequest>>();

        // PATCH /api/conversations/{id}
        group.MapPatch("/{id:guid}", async (
            Guid id,
            RenameConversationRequest request,
            RenameConversationUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var result = await useCase.ExecuteAsync(id, request, cancellationToken);

            if (!result.IsSuccess)
            {
                if (result.ErrorMessage == "Conversation not found")
                {
                    return Results.NotFound(new { error = result.ErrorMessage });
                }
                return Results.BadRequest(new { error = result.ErrorMessage });
            }

            return Results.Ok(result.Value);
        })
        .AddEndpointFilter<ValidationFilter<RenameConversationRequest>>();

        // POST /api/conversations/{id}/attachments
        group.MapPost("/{id:guid}/attachments", async (
            Guid id,
            HttpRequest request,
            IConversationRepository conversationRepository,
            IImageStorageService imageStorageService,
            CancellationToken cancellationToken) =>
        {
            // Confirma que a conversa existe antes de gravar qualquer ficheiro em disco
            var conversation = await conversationRepository.GetByIdAsync(id, cancellationToken);
            if (conversation == null)
                return Results.NotFound(new { error = "Conversation not found" });

            // Minimal APIs suportam IFormFile via [FromForm], mas para um único campo
            // de ficheiro é mais direto ler Request.Form.Files diretamente —> evita
            // criar um DTO extra só para isto.
            if (!request.HasFormContentType)
                return Results.BadRequest(new { error = "Request must be multipart/form-data" });

            var form = await request.ReadFormAsync(cancellationToken);
            var file = form.Files.GetFile("image");

            if (file == null || file.Length == 0)
                return Results.BadRequest(new { error = "No image file provided" });

            try
            {
                using (var stream = file.OpenReadStream())
                {
                    var relativeUrl = await imageStorageService.SaveAsync(
                        id,
                        stream,
                        file.ContentType,
                        file.Length,
                        cancellationToken
                    );
                    return Results.Ok(new { imageUrl = relativeUrl });
                }
            }
            catch (ArgumentException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });


        // DELETE /api/conversations/{id}
        group.MapDelete("/{id:guid}", async (
            Guid id,
            DeleteConversationUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var result = await useCase.ExecuteAsync(id, cancellationToken);

            if (!result.IsSuccess)
                return Results.NotFound(new { error = result.ErrorMessage });

            return Results.NoContent();
        });
    }

    /// <summary>
    /// Converte a sequência da Application numa sequência de itens SSE nativos.
    /// O tipo object permite que chunk, done e error tenham payloads JSON diferentes,
    /// mantendo uma única sequência IAsyncEnumerable<SseItem<object>>.
    /// </summary>
    private static async IAsyncEnumerable<SseItem<object>> ToSseStreamAsync(
        IAsyncEnumerable<StreamEvent<SendMessageResponse>> events,
        MessageResponse persistedUserMessage,
        [EnumeratorCancellation] CancellationToken cancellationToken
    )
    {
        await foreach (var streamEvent in events.WithCancellation(cancellationToken))
        {
            var (eventName, payload) = ToSseItem(streamEvent, persistedUserMessage);
            yield return new SseItem<object>(payload, eventName);
        }
    }

    /// <summary>
    /// Traduz um StreamEvent da Application layer no par (nome do evento SSE, payload a serializar).
    /// Fronteira explícita entre "conceito de domínio" (StreamEvent) e "conceito de transporte" (SSE) —
    /// é só aqui, na WebApi, que sabemos que "Chunk" se chama "chunk" no protocolo SSE.
    /// </summary>
    private static (string EventName, object Payload) ToSseItem(
        StreamEvent<SendMessageResponse> streamEvent,
        MessageResponse persistedUserMessage)
    {
        return streamEvent.Kind switch
        {
            StreamEventKind.Chunk => ("chunk", new { text = streamEvent.ChunkText }),
            StreamEventKind.Done => ("done", streamEvent.DonePayload
                    ?? throw new InvalidOperationException("Done event without payload")),
            StreamEventKind.Error => ("error", new
            {
                error = new
                {
                    code = "STREAM_FAILED",
                    message = streamEvent.ErrorMessage ?? "Failure to communicate with Claude"
                },
                userMessage = persistedUserMessage
            }),
            _ => throw new InvalidOperationException("Unknown stream event kind")
        };
    }
}
