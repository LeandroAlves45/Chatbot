using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using Application.Abstractions;
using Application.Common;
using Application.DTOs;
using Application.UseCases;
using Domain.Constants;
using Domain.Interfaces;
using WebApi.Filters;
using WebApi.RateLimiting;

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
            .RequireAuthorization("AllowedUser");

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

        group.MapGet("/", async (
            GetConversationsUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var result = await useCase.ExecuteAsync(cancellationToken);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : result.Error.ToHttpProblem();
        });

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

            // O conteúdo privado não pode ser reutilizado por caches partilhados.
            httpContext.Response.Headers.CacheControl = "private, no-store";

            return Results.File(
                result.Value.Content,
                result.Value.ContentType,
                enableRangeProcessing: false);
        });

        group.MapGet("/{id:guid}/messages", async (
            Guid id,
            DateTimeOffset? beforeCreatedAt,
            Guid? beforeId,
            int? take,
            GetMessagesUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            if (beforeCreatedAt.HasValue != beforeId.HasValue)
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "invalid_pagination_cursor",
                    detail: "beforeCreatedAt and beforeId must be provided together"
                );
            }

            var before = beforeCreatedAt.HasValue
                ? new MessagePageCursor(
                    beforeCreatedAt.Value.UtcDateTime,
                    beforeId!.Value
                )
                : null;

            var result = await useCase.ExecuteAsync(
                id,
                before,
                take ?? GetMessagesUseCase.DefaultPageSize,
                cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : result.Error.ToHttpProblem();
        });

        group.MapPost("/{id:guid}/messages", async (
            Guid id,
            SendMessageRequest request,
            SendMessageUseCase useCase,
            IStreamingConcurrencyGate concurrencyGate,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var lease = concurrencyGate.TryAcquire();
            if (lease is null)
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status429TooManyRequests,
                    title: "stream_concurrency_exceeded",
                    detail: "Another response is already being generated"
                );
            }

            SendMessageUseCase.StreamPreparation preparation;

            try
            {
                var preparationResult = await useCase.PrepareAsync(
                    id,
                    request,
                    cancellationToken
                );

                if (!preparationResult.IsSuccess)
                {
                    await lease.DisposeAsync();
                    return preparationResult.Error.ToHttpProblem();
                }

                preparation = preparationResult.Value;
            }
            catch
            {
                await lease.DisposeAsync();
                throw;
            }

            httpContext.Response.Headers["X-Accel-Buffering"] = "no";

            var sseEvents = ToSseStreamAsync(
                useCase.StreamAssistantReplyAsync(
                    preparation,
                    cancellationToken
                ),
                preparation.PersistedUserMessage,
                lease,
                cancellationToken
            );

            return TypedResults.ServerSentEvents(sseEvents);
        })
        .AddEndpointFilter<ValidationFilter<SendMessageRequest>>()
        .RequireRateLimiting(RateLimitPolicies.Anthropic);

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

            const long MultipartOverheadAllowance = 1 * 1024 * 1024;

            var maximumMultipartLength =
                ImageAttachmentRules.MaxSizeInBytes + MultipartOverheadAllowance;

            if (request.ContentLength > maximumMultipartLength)
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status413PayloadTooLarge,
                    title: "attachment_too_large",
                    detail: "Image file is too large."
                );
            }

            var form = await request.ReadFormAsync(cancellationToken);
            var file = form.Files.GetFile("file");

            if (file is null || file.Length == 0)
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "attachment_file_required",
                    detail: "A non-empty image file is required."
                );
            }

            if (file.Length > ImageAttachmentRules.MaxSizeInBytes)
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status413PayloadTooLarge,
                    title: "attachment_too_large",
                    detail: "Image file is too large."
                );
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
        })
        .RequireRateLimiting(RateLimitPolicies.Attachments);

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
    /// Mantém o lease durante a enumeração SSE e liberta-o em qualquer terminação.
    /// </summary>
    private static async IAsyncEnumerable<SseItem<object>> ToSseStreamAsync(
        IAsyncEnumerable<StreamEvent<SendMessageResponse>> events,
        MessageResponse persistedUserMessage,
        IAsyncDisposable lease,
        [EnumeratorCancellation] CancellationToken cancellationToken
    )
    {
        await using (lease)
        {
            await foreach (var streamEvent in events.WithCancellation(cancellationToken))
            {
                var (eventName, payload) = ToSseItem(streamEvent, persistedUserMessage);
                yield return new SseItem<object>(payload, eventName);
            }
        }
    }

    /// <summary>
    /// Traduz eventos da Application para o contrato de transporte SSE da WebApi.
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
