using Application.Abstractions;
using StackExchange.Redis;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Caching;

/// <summary>
/// Implementa cache Redis com serialização JSON.
/// Falhas esperadas de comunicação e dados JSON corrompidos são tratadas
/// como cache miss ou operações sem efeito. Cancelamento, argumentos
/// inválidos e erros de programação continuam a propagar.
/// </summary>
public sealed class RedisCacheService : ICacheService
{
    private readonly IConnectionMultiplexer _connectionMultiplexer;
    private readonly ILogger<RedisCacheService> _logger;

    /// <summary>
    /// Injeta a ligação partilhada ao Redis e o logger Serilog.
    /// </summary>
    public RedisCacheService(IConnectionMultiplexer connectionMultiplexer, ILogger<RedisCacheService> logger)
    {
        _connectionMultiplexer = connectionMultiplexer;
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        ValidateKey(key);
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            var db = _connectionMultiplexer.GetDatabase();
            var redisValue = await db.StringGetAsync(key);

            if (!redisValue.HasValue)
            {
                return default; // cache miss
            }

            try
            {
                return JsonSerializer.Deserialize<T>(redisValue.ToString());
            }
            catch (JsonException ex)
            {
                // Dados corrompidos ou de uma versão anterior do DTO -> trata-se como cache miss
                _logger.LogWarning(ex,
                    "Invalid JSON in Redis cache for key {CacheKey}. Treating as cache miss.",
                    key);

                // Remover evita repetir o mesmo warning em cada leitura.
                await SafeDeleteCorruptedEntryAsync(db, key, cancellationToken);
                return default;
            }
        }
        catch (RedisException ex)
        {
            // Redis inatingível, (container em baixo, add-on não provisionado, etc.)
            LogRedisFallback(ex, "get", key);
            return default;
        }
    }

    /// <inheritdoc/>
    public async Task SetAsync<T>(
        string key,
        T value,
        TimeSpan timeToLive,
        CancellationToken cancellationToken = default)
    {
        ValidateKey(key);
        ArgumentNullException.ThrowIfNull(value, nameof(value));

        if (timeToLive <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(timeToLive), "TimeToLive must be greater than zero.");
        }
        cancellationToken.ThrowIfCancellationRequested();

        // Serializer fora do catch do Redis mantém os erros de programação visíveis
        var json = JsonSerializer.Serialize(value);

        try
        {
            var db = _connectionMultiplexer.GetDatabase();
            await db.StringSetAsync(key, json, timeToLive);
        }
        catch (RedisException ex)
        {
            // Redis inatingível, (container em baixo, add-on não provisionado, etc.)
            LogRedisFallback(ex, "set", key);
        }
    }

    /// <inheritdoc/>
    public async Task RemoveAsync(
        string key,
        CancellationToken cancellationToken = default)
    {
        ValidateKey(key);
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            var db = _connectionMultiplexer.GetDatabase();
            await db.KeyDeleteAsync(key);
        }
        catch (RedisException ex)
        {
            LogRedisFallback(ex, "remove", key);
        }
    }

    // ─────────────────────────────────────────────
    // Helper privado do módulo
    // ─────────────────────────────────────────────

    /// <summary>
    /// Remove uma entrada corrompida sem transformar uma falha do Redis
    /// numa falha da operação principal.
    /// </summary>
    private async Task SafeDeleteCorruptedEntryAsync(
        IDatabase db,
        string key,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            await db.KeyDeleteAsync(key);
        }
        catch (RedisException ex)
        {
            // A leitura já será tratada como cache miss. Uma segunda falha
            // durante a limpeza não pode impedir a leitura da base de dados.
            LogRedisFallback(ex, "remove-corrupted", key);
        }
    }

    /// <summary>
    /// Regista uma falha esperada do Redis sem interromper a operação principal.
    /// </summary>
    private void LogRedisFallback(RedisException ex, string operation, string key)
    {
        _logger.LogWarning(
            exception: ex,
            "Redis {Operation} failed for key {CacheKey}. Continuing without cache",
            operation,
            key
        );
    }

    /// <summary>
    /// Impede operações com chaves vazias, que representam erros de programação.
    /// </summary>
    private static void ValidateKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key, nameof(key));
    }
}

