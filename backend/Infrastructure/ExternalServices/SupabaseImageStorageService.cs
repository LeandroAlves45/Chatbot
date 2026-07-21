using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Domain.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.ExternalServices;

/// <summary>
/// Acede ao Storage API com uma credencial exclusiva do servidor.
/// O bucket deve permanecer privado.
/// </summary>
public sealed class SupabaseImageStorageService : IImageStorageService
{
    private readonly HttpClient _httpClient;
    private readonly SupabaseStorageOptions _options;
    private readonly ILogger<SupabaseImageStorageService> _logger;

    public SupabaseImageStorageService(
        HttpClient httpClient,
        IOptions<SupabaseStorageOptions> options,
        ILogger<SupabaseImageStorageService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;

    }

    public async Task SaveAsync(
        string storagePath,
        ReadOnlyMemory<byte> content,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(
            HttpMethod.Post,
            $"storage/v1/object/{Encode(_options.Bucket)}/{EncodePath(storagePath)}"
        );

        request.Headers.TryAddWithoutValidation("x-upsert", "false");
        request.Content = new ByteArrayContent(content.ToArray());
        request.Content.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);

        using var response = await _httpClient.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        if (response.IsSuccessStatusCode)
            return;

        _logger.LogError(
            "Supabase Storage upload failed with status {StatusCode}",
            (int)response.StatusCode);

        throw new HttpRequestException(
            "Private image upload failed",
            null,
            response.StatusCode);
    }

    public async Task<StoredImageContent?> DownloadAsync(
        string storagePath,
        CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(
            HttpMethod.Get,
            $"storage/v1/object/{Encode(_options.Bucket)}/{EncodePath(storagePath)}"
        );

        using var response = await _httpClient.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError(
                "Supabase Storage download failed with status {StatusCode}",
                (int)response.StatusCode);

            throw new HttpRequestException(
                "Private image download failed",
                null,
                response.StatusCode);
        }

        var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        var contentType = response.Content.Headers.ContentType?.MediaType
            ?? "application/octet-stream";

        return new StoredImageContent(bytes, contentType);
    }

    public async Task DeleteAsync(
        string storagePath,
        CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(
            HttpMethod.Delete,
            $"storage/v1/object/{Encode(_options.Bucket)}"
        );
        request.Content = JsonContent.Create(new
        {
            prefixes = new[] { storagePath }
        });

        using var response = await _httpClient.SendAsync(request, cancellationToken);

        if (response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.NotFound)
            return;

        _logger.LogError(
            "Supabase Storage delete failed with status {StatusCode} for object hash {PathHash}",
            (int)response.StatusCode,
            storagePath.GetHashCode(StringComparison.Ordinal));

        throw new HttpRequestException(
            "Private image deletion failed",
            null,
            response.StatusCode);
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string relativeUrl)
    {
        var request = new HttpRequestMessage(method, relativeUrl);
        request.Headers.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            _options.SecretKey);

        request.Headers.TryAddWithoutValidation("apikey", _options.SecretKey);
        return request;
    }

    private static string Encode(string segment) => Uri.EscapeDataString(segment);

    private static string EncodePath(string storagePath) =>
        string.Join(
            "/",
            storagePath.Split(
                '/',
                StringSplitOptions.RemoveEmptyEntries
            ).Select(Encode)
        );
}
