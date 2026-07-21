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
                : result.Error.ToHttpProblem();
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
                : result.Error.ToHttpProblem();
        });

        // GET /api/conversations/{id}/attachments/{attachmentId}
        group.MapGet("/{id:guid}/attachments/{attachmentId:guid}", async (
            Guid id,
            Guid attachmentId,
            GetAttachmentContentUseCase useCase,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await useCase.ExecuteAsync(
                id,
                attachmentId,
                cancellationToken);

            if (!result.IsSuccess)
                return result.Error.ToHttpProblem();

            // O contéudo é privado e não pode ser reutilizado por caches partilhados.
            httpContext.Response.Headers.CacheControl = "private, no-store";

            return Results.File(
                result.Value.Content,
                result.Value.ContentType,
                enableRangeProcessing: false);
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
                : result.Error.ToHttpProblem();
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
                return preparationResult.Error.ToHttpProblem();
            }

            var preparation = preparationResult.Value;

            var persistedUserMessage = MessageResponseMapper.ToResponse(
                preparation.UserMessageEntity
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
                return result.Error.ToHttpProblem();

            return Results.Ok(result.Value);
        })
        .AddEndpointFilter<ValidationFilter<RenameConversationRequest>>();

        // POST /api/conversations/{id}/attachments
        group.MapPost("/{id:guid}/attachments", async (
            Guid id,
            HttpRequest request,
            UploadAttachmentUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            if (!request.HasFormContentType)
            {
                return Results.BadRequest(new
                {
                    error = "Request must be multipart/form-data"
                });
            }

            var form = await request.ReadFormAsync(cancellationToken);
            var file = form.Files.GetFile("image");

            if (file is null || file.Length == 0)
            {
                return Results.BadRequest(new
                {
                    error = "No image file provided"
                });
            }

            await using var source = file.OpenReadStream();

            var result = await useCase.ExecuteAsync(
                id,
                source,
                file.ContentType,
                file.Length,
                cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : result.Error.ToHttpProblem();
        });


        // DELETE /api/conversations/{id}
        group.MapDelete("/{id:guid}", async (
            Guid id,
            DeleteConversationUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var result = await useCase.ExecuteAsync(id, cancellationToken);

            if (!result.IsSuccess)
                return result.Error.ToHttpProblem();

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
                    code = streamEvent.Error?.Code ?? "stream_failed",
                    message = streamEvent.Error?.Message ?? "Failure to communicate with Claude"
                },
                userMessage = persistedUserMessage
            }),
            _ => throw new InvalidOperationException("Unknown stream event kind")
        };
    }
}
