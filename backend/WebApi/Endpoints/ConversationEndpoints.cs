using Application.UseCases;
using Application.DTOs;
using Application.Common;
using WebApi.Filters;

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
        var group = app.MapGroup("/api/conversations");

        // POST /api/conversations
        group.MapPost("/", async (
            CreateConversationRequest request,
            CreateConversationUseCase useCase,
            CancellationToken cancellationToken
        ) =>
        {
            var result = await useCase.ExecuteAsync(request, cancellationToken);
            return result.IsSuccess
                ? Results.Created($"/api/conversations/{result.Value!.Id}", result.Value)
                : Results.BadRequest(new { error = result.ErrorMessage });
        })
        .AddEndpointFilter<ValidationFilter<CreateConversationRequest>>();

        // GET /api/conversations
        group.MapGet("/", async (
            GetConversationsUseCase useCase,
            CancellationToken cancellationToken
        ) =>
        {
            var result = await useCase.ExecuteAsync(cancellationToken);
            return Results.Ok(result.Value);
        });

        // GET /api/conversations/{id}/messages
        group.MapGet("/{id:guid}/messages", async (
            Guid id,
            GetMessagesUseCase useCase,
            CancellationToken cancellationToken
        ) =>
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
            CancellationToken cancellationToken
        ) =>
        {
            var result = await useCase.ExecuteAsync(id, request, cancellationToken);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.NotFound(new { error = result.ErrorMessage });
        })
        .AddEndpointFilter<ValidationFilter<SendMessageRequest>>();
    }
}