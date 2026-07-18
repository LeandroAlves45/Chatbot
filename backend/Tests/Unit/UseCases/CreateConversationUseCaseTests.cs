using Xunit;
using Moq;
using Application.Abstractions;
using Application.Common;
using Application.UseCases;
using Application.DTOs;
using Domain.Interfaces;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Tests.Unit.UseCases;

public class CreateConversationUseCaseTests
{
    [Fact]
    public async Task ExecuteAsync_WithValidTitle_ShouldReturnResultSuccessWithTitle()
    {
        // Arrange
        // Cria o mock do IConversationRepository e do IUnitOfWork
        var mockRepo = new Mock<IConversationRepository>();
        var mockUnitOfWork = new Mock<IUnitOfWork>();
        var mockCache = new Mock<ICacheService>();

        // Cria o UseCase real, injetando os mocks das dependências
        var useCase = new CreateConversationUseCase(
            mockRepo.Object,
            mockUnitOfWork.Object,
            mockCache.Object
        );

        // CreateConversationRequest é um record posicional: new Tipo(valor), não object initializer
        var request = new CreateConversationRequest("Test Conversation");

        // Act
        var result = await useCase.ExecuteAsync(request);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value); // Informa o compilador e o teste que o Value não é nulo daqui para a frente
        Assert.Equal("Test Conversation", result.Value.Title);
        // Verifica que o Repo foi chamado exatamente uma vez em Add, e o UnitOfWork em SaveChangesAsync
        mockRepo.Verify(repo => repo.Add(It.IsAny<Conversation>()), Times.Once);
        mockUnitOfWork.Verify(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        mockCache.Verify(
            cache => cache.RemoveAsync(CacheKeys.ConversationsList, It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Fact]
    public async Task ExecuteAsync_WhenSaveFails_ShouldNotInvalidateCache()
    {
        var mockRepo = new Mock<IConversationRepository>();
        var mockUnitOfWork = new Mock<IUnitOfWork>();
        var mockCache = new Mock<ICacheService>();
        mockUnitOfWork
            .Setup(uow => uow.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DbUpdateException("Persistence failed"));

        var useCase = new CreateConversationUseCase(
            mockRepo.Object,
            mockUnitOfWork.Object,
            mockCache.Object
        );

        await Assert.ThrowsAsync<DbUpdateException>(
            () => useCase.ExecuteAsync(new CreateConversationRequest("Conversation"))
        );

        mockCache.Verify(
            cache => cache.RemoveAsync(CacheKeys.ConversationsList, It.IsAny<CancellationToken>()),
            Times.Never
        );
    }
}
