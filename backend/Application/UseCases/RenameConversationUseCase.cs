using Application.Abstractions;
using Application.Common;
using Application.DTOs;
using Domain.Entities;
using Domain.Interfaces;

namespace Application.UseCases;

/// <summary>
/// Renomeia uma conversa existente
/// </summary>
public class RenameConversationUseCase
{
    private readonly IConversationRepository _conversationRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cacheService;

    /// <summary>
    /// Injeta o repositório de conversas e o unit of work
    /// </summary>
    public RenameConversationUseCase(
        IConversationRepository conversationRepository,
        IUnitOfWork unitOfWork,
        ICacheService cacheService
    )
    {
        _conversationRepository = conversationRepository;
        _unitOfWork = unitOfWork;
        _cacheService = cacheService;
    }

    /// <summary>
    /// Executa o useCase
    /// Usa Result<T> para encapsular o resultado do use case.
    /// Usa ConversationResponse como tipo de retorno.
    /// </summary>
    public async Task<Result<ConversationResponse>> ExecuteAsync(
        Guid conversationId,
        RenameConversationRequest request,
        CancellationToken cancellationToken = default)
    {
        var conversation = await _conversationRepository.GetByIdAsync(conversationId, cancellationToken);

        // Validações de negócio
        if (conversation is null)
            return Result<ConversationResponse>.Failure(ApplicationErrors.ConversationNotFound);

        try
        {
            // A validação de invariante (título vazio, tamanho máx.) vive dentro
            // da entidade. Aqui só se traduz a exceção de domínio (ArgumentException)
            // num Result de falha, sem usar exceções como fluxo de controlo normal
            // daqui para cima.
            conversation.Rename(request.Title);
        }
        catch (ArgumentException)
        {
            return Result<ConversationResponse>.Failure(
                ApplicationErrors.InvalidConversationTitle
            );
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var response = new ConversationResponse(
            conversation.Id,
            conversation.Title,
            conversation.CreatedAt,
            conversation.UpdatedAt
        );

        // Remove a lista de conversas do cache para forçar a atualização na próxima leitura
        await _cacheService.RemoveAsync(CacheKeys.ConversationsList, CancellationToken.None);

        return Result<ConversationResponse>.Success(response);
    }
}
