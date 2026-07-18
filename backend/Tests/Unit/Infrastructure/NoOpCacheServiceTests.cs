using Infrastructure.Caching;
using Xunit;

namespace Tests.Unit.Infrastructure;

/// <summary>
/// NoOpCacheService não precisa de TestContainers -> não fala com nenhum backend real,
/// por isso este é um teste unitário puro, sem dependências externas.
/// </summary>
public class NoOpCacheServiceTests
{
    [Fact]
    public async Task GetAsync_Always_ReturnsNull()
    {
        var service = new NoOpCacheService();
        var result = await service.GetAsync<string>("any-key");
        Assert.Null(result);
    }

    [Fact]
    public async Task SetAsync_DoesNotThrow()
    {
        var service = new NoOpCacheService();
        var exception = await Record.ExceptionAsync(
            () => service.SetAsync("any-key", "value", TimeSpan.FromMinutes(5)));
        Assert.Null(exception);
    }

    [Fact]
    public async Task SetAsync_WithZeroOrNegativeTtl_ThrowsArgumentOutOfRangeException()
    {
        var service = new NoOpCacheService();
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => service.SetAsync("any-key", "value", TimeSpan.Zero));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => service.SetAsync("any-key", "value", TimeSpan.FromMinutes(-5)));
    }

    [Fact]
    public async Task RemoveAsync_DoesNotThrow()
    {
        var service = new NoOpCacheService();
        var exception = await Record.ExceptionAsync(() => service.RemoveAsync("any-key"));
        Assert.Null(exception);
    }
}
