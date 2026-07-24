using Application.Common;

namespace Tests.Unit.WebApi;

/// <summary>
/// Testa a concorrência de streaming de respostas do Web API.
/// </summary>
public sealed class StreamingConcurrencyGateTests
{
    [Fact]
    public async Task TryAcquire_WithTwoActiveLeases_RejectsThirdLease()
    {
        // Arrange
        using var subject = new StreamingConcurrencyGate();
        await using var first = subject.TryAcquire();
        await using var second = subject.TryAcquire();

        // Act
        var third = subject.TryAcquire();

        // Assert
        Assert.Null(third);
    }

    [Fact]
    public async Task DisposeAsync_AfterReleasingLease_AllowsAnotherLease()
    {
        // Arrange
        using var subject = new StreamingConcurrencyGate();
        var first = subject.TryAcquire();
        await first!.DisposeAsync();

        // Act
        await using var next = subject.TryAcquire();

        // Assert
        Assert.NotNull(next);
    }
}
