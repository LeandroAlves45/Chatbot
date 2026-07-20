using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.AspNetCore.Authentication;
using Moq;

using Application.Abstractions;
using Application.Common;
using Application.DTOs;
using Domain.Constants;
using Domain.Entities;
using Domain.Interfaces;

namespace Tests.Integration.WebApi;

/// <summary>
/// Arranca a WebApi em memória com use cases, validators e policies reais, substituindo
/// apenas autenticação externa, persistência, cache, ficheiros e Anthropic por doubles.
/// </summary>
public sealed class ConversationEndpointsFactory : WebApplicationFactory<Program>
{
    /// <summary>
    /// UUID aceite pela configuração de autorização do host de testes.
    /// </summary>
    public const string AllowedSubject = "11111111-1111-1111-1111-111111111111";

    private readonly string? _authenticatedSubject;

    public Mock<IConversationRepository> Repository { get; } = new();
    public Mock<IUnitOfWork> UnitOfWork { get; } = new();
    public Mock<ICacheService> CacheService { get; } = new();
    public Mock<IImageStorageService> ImageStorageService { get; } = new();
    public Mock<IAnthropicService> AnthropicService { get; } = new();

    /// <summary>
    /// Cria um host autenticado como o utilizador permitido por omissão.
    /// Passar <see langword="null"/> simula um pedido anónimo.
    /// </summary>
    public ConversationEndpointsFactory(string? authenticatedSubject = AllowedSubject)
    {
        _authenticatedSubject = authenticatedSubject;

        UnitOfWork
            .Setup(unitOfWork => unitOfWork.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        CacheService
            .Setup(cache => cache.RemoveAsync(
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        ImageStorageService
            .Setup(storage => storage.DeleteConversationImagesAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    /// <summary>
    /// Configura um host determinístico e sem dependências externas.
    /// </summary>
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] =
                    "Host=127.0.0.1;Port=5432;Database=unused_test;Username=test;Password=test",
                ["ConnectionStrings:Redis"] = string.Empty,
                ["ANTHROPIC_API_KEY"] = "sk-ant-fake-key",
                ["Authentication:SupabaseUrl"] = "https://test-project.supabase.co",
                ["Authentication:AllowedUserId"] = AllowedSubject
            });
        });
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IConversationRepository>();
            services.RemoveAll<IUnitOfWork>();
            services.RemoveAll<ICacheService>();
            services.RemoveAll<IImageStorageService>();
            services.RemoveAll<IAnthropicService>();

            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = TestAuthenticationHandler.SchemeName;
                options.DefaultChallengeScheme = TestAuthenticationHandler.SchemeName;
                options.DefaultForbidScheme = TestAuthenticationHandler.SchemeName;
            })
            .AddScheme<TestAuthenticationOptions, TestAuthenticationHandler>(
                TestAuthenticationHandler.SchemeName,
                options => options.Subject = _authenticatedSubject);

            services.AddSingleton(Repository.Object);
            services.AddSingleton(UnitOfWork.Object);
            services.AddSingleton(CacheService.Object);
            services.AddSingleton(ImageStorageService.Object);
            services.AddSingleton(AnthropicService.Object);
        });
    }
}

/// <summary>
/// Verifica o contrato HTTP das rotas de conversas, incluindo validação, uploads e o
/// protocolo de streaming Server Sent Events.
/// </summary>
[Collection(WebApiIntegrationCollection.Name)]
public class ConversationEndpointsTests
{
    private sealed record ParsedSseEvent(string Name, string Data);

    [Fact]
    public async Task PostConversations_WithValidTitle_Returns201AndCreatedConversation()
    {
        using var factory = new ConversationEndpointsFactory();
        using var client = factory.CreateClient(CreateClientOptions());

        var response = await client.PostAsJsonAsync(
            "/api/conversations",
            new CreateConversationRequest("New conversation"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ConversationResponse>();
        Assert.NotNull(body);
        Assert.Equal("New conversation", body.Title);
        Assert.Equal($"/api/conversations/{body.Id}", response.Headers.Location?.ToString());
        factory.Repository.Verify(
            repository => repository.Add(It.Is<Conversation>(conversation =>
                conversation.Id == body.Id &&
                conversation.UserId == DefaultUser.Id &&
                conversation.Title == "New conversation")),
            Times.Once);
    }

    [Fact]
    public async Task PostConversations_WithEmptyTitle_ReturnsValidationProblem()
    {
        using var factory = new ConversationEndpointsFactory();
        using var client = factory.CreateClient(CreateClientOptions());

        var response = await client.PostAsJsonAsync(
            "/api/conversations",
            new CreateConversationRequest(string.Empty));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(body.RootElement.GetProperty("errors").TryGetProperty("Title", out _));
        factory.Repository.Verify(
            repository => repository.Add(It.IsAny<Conversation>()),
            Times.Never);
    }

    [Fact]
    public async Task GetConversations_WithExistingConversations_Returns200WithList()
    {
        using var factory = new ConversationEndpointsFactory();
        var older = CreateConversation(title: "Older", updatedAt: FixedDate.AddDays(-1));
        var newer = CreateConversation(title: "Newer", updatedAt: FixedDate);
        factory.CacheService
            .Setup(cache => cache.GetAsync<IReadOnlyList<ConversationResponse>>(
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<ConversationResponse>?)null);
        factory.Repository
            .Setup(repository => repository.GetAllByUserIdAsync(
                DefaultUser.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([older, newer]);
        using var client = factory.CreateClient(CreateClientOptions());

        var response = await client.GetAsync("/api/conversations");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<List<ConversationResponse>>();
        Assert.NotNull(body);
        Assert.Equal(["Newer", "Older"], body.Select(conversation => conversation.Title));
    }

    [Fact]
    public async Task GetMessages_WithExistingConversation_Returns200WithMessages()
    {
        using var factory = new ConversationEndpointsFactory();
        var conversation = CreateConversation();
        conversation.Messages.Add(CreateMessage(
            conversation.Id,
            "assistant",
            "Second",
            FixedDate.AddMinutes(1)));
        conversation.Messages.Add(CreateMessage(
            conversation.Id,
            "user",
            "First",
            FixedDate));
        SetupMessagesCacheMiss(factory);
        factory.Repository
            .Setup(repository => repository.GetByIdWithMessagesAsync(
                conversation.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(conversation);
        using var client = factory.CreateClient(CreateClientOptions());

        var response = await client.GetAsync(
            $"/api/conversations/{conversation.Id}/messages");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<List<MessageResponse>>();
        Assert.NotNull(body);
        Assert.Equal(["First", "Second"], body.Select(message => message.Content));
    }

    [Fact]
    public async Task GetMessages_WithUnknownConversation_Returns404()
    {
        using var factory = new ConversationEndpointsFactory();
        var conversationId = Guid.NewGuid();
        SetupMessagesCacheMiss(factory);
        factory.Repository
            .Setup(repository => repository.GetByIdWithMessagesAsync(
                conversationId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Conversation?)null);
        using var client = factory.CreateClient(CreateClientOptions());

        var response = await client.GetAsync(
            $"/api/conversations/{conversationId}/messages");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Conversation not found", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task PatchConversation_WithExistingConversation_Returns200WithRenamedConversation()
    {
        using var factory = new ConversationEndpointsFactory();
        var conversation = CreateConversation(title: "Old title");
        factory.Repository
            .Setup(repository => repository.GetByIdAsync(
                conversation.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(conversation);
        using var client = factory.CreateClient(CreateClientOptions());

        var response = await client.PatchAsJsonAsync(
            $"/api/conversations/{conversation.Id}",
            new RenameConversationRequest("New title"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ConversationResponse>();
        Assert.NotNull(body);
        Assert.Equal("New title", body.Title);
        Assert.Equal("New title", conversation.Title);
    }

    [Fact]
    public async Task PatchConversation_WithUnknownConversation_Returns404()
    {
        using var factory = new ConversationEndpointsFactory();
        var conversationId = Guid.NewGuid();
        factory.Repository
            .Setup(repository => repository.GetByIdAsync(
                conversationId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Conversation?)null);
        using var client = factory.CreateClient(CreateClientOptions());

        var response = await client.PatchAsJsonAsync(
            $"/api/conversations/{conversationId}",
            new RenameConversationRequest("New title"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Conversation not found", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task PatchConversation_WithInvalidTitle_ReturnsValidationProblem()
    {
        using var factory = new ConversationEndpointsFactory();
        var conversation = CreateConversation();
        using var client = factory.CreateClient(CreateClientOptions());

        var response = await client.PatchAsJsonAsync(
            $"/api/conversations/{conversation.Id}",
            new RenameConversationRequest(string.Empty));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(body.RootElement.GetProperty("errors").TryGetProperty("Title", out _));
        factory.Repository.Verify(
            repository => repository.GetByIdAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task DeleteConversation_WithExistingConversation_Returns204()
    {
        using var factory = new ConversationEndpointsFactory();
        var conversation = CreateConversation();
        factory.Repository
            .Setup(repository => repository.GetByIdAsync(
                conversation.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(conversation);
        factory.Repository
            .Setup(repository => repository.DeleteAsync(
                conversation,
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        using var client = factory.CreateClient(CreateClientOptions());

        var response = await client.DeleteAsync($"/api/conversations/{conversation.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsStringAsync());
        factory.Repository.Verify(
            repository => repository.DeleteAsync(
                conversation,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DeleteConversation_WithUnknownConversation_Returns404()
    {
        using var factory = new ConversationEndpointsFactory();
        var conversationId = Guid.NewGuid();
        factory.Repository
            .Setup(repository => repository.GetByIdAsync(
                conversationId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Conversation?)null);
        using var client = factory.CreateClient(CreateClientOptions());

        var response = await client.DeleteAsync($"/api/conversations/{conversationId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task PostAttachment_WithUnknownConversation_Returns404()
    {
        using var factory = new ConversationEndpointsFactory();
        var conversationId = Guid.NewGuid();
        factory.Repository
            .Setup(repository => repository.GetByIdAsync(
                conversationId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Conversation?)null);
        using var client = factory.CreateClient(CreateClientOptions());
        using var content = CreateImageMultipart();

        var response = await client.PostAsync(
            $"/api/conversations/{conversationId}/attachments",
            content);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        factory.ImageStorageService.Verify(
            storage => storage.SaveAsync(
                It.IsAny<Guid>(),
                It.IsAny<Stream>(),
                It.IsAny<string>(),
                It.IsAny<long>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task PostAttachment_WithoutMultipartContentType_Returns400()
    {
        using var factory = new ConversationEndpointsFactory();
        var conversation = CreateConversation();
        SetupExistingConversation(factory, conversation);
        using var client = factory.CreateClient(CreateClientOptions());

        var response = await client.PostAsJsonAsync(
            $"/api/conversations/{conversation.Id}/attachments",
            new { image = "not multipart" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("multipart/form-data", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task PostAttachment_WithoutImageFile_Returns400()
    {
        using var factory = new ConversationEndpointsFactory();
        var conversation = CreateConversation();
        SetupExistingConversation(factory, conversation);
        using var client = factory.CreateClient(CreateClientOptions());
        using var content = new MultipartFormDataContent();
        content.Add(new StringContent("value"), "metadata");

        var response = await client.PostAsync(
            $"/api/conversations/{conversation.Id}/attachments",
            content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("No image file provided", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task PostAttachment_WithInvalidImage_Returns400()
    {
        using var factory = new ConversationEndpointsFactory();
        var conversation = CreateConversation();
        SetupExistingConversation(factory, conversation);
        factory.ImageStorageService
            .Setup(storage => storage.SaveAsync(
                conversation.Id,
                It.IsAny<Stream>(),
                It.IsAny<string>(),
                It.IsAny<long>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ArgumentException("Unsupported image type"));
        using var client = factory.CreateClient(CreateClientOptions());
        using var content = CreateImageMultipart(contentType: "text/plain");

        var response = await client.PostAsync(
            $"/api/conversations/{conversation.Id}/attachments",
            content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Unsupported image type", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task PostAttachment_WithValidImage_Returns200WithImageUrl()
    {
        using var factory = new ConversationEndpointsFactory();
        var conversation = CreateConversation();
        var bytes = new byte[] { 137, 80, 78, 71 };
        const string expectedUrl = "/uploads/image.png";
        SetupExistingConversation(factory, conversation);
        factory.ImageStorageService
            .Setup(storage => storage.SaveAsync(
                conversation.Id,
                It.IsAny<Stream>(),
                "image/png",
                bytes.Length,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedUrl);
        using var client = factory.CreateClient(CreateClientOptions());
        using var content = CreateImageMultipart(bytes: bytes);

        var response = await client.PostAsync(
            $"/api/conversations/{conversation.Id}/attachments",
            content);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(expectedUrl, body.RootElement.GetProperty("imageUrl").GetString());
        factory.ImageStorageService.Verify(
            storage => storage.SaveAsync(
                conversation.Id,
                It.IsAny<Stream>(),
                "image/png",
                bytes.Length,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task PostMessages_WithUnknownConversation_Returns404BeforeStreamingStarts()
    {
        using var factory = new ConversationEndpointsFactory();
        var conversationId = Guid.NewGuid();
        factory.Repository
            .Setup(repository => repository.GetByIdWithMessagesAsync(
                conversationId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Conversation?)null);
        using var client = factory.CreateClient(CreateClientOptions());

        var response = await client.PostAsJsonAsync(
            $"/api/conversations/{conversationId}/messages",
            new SendMessageRequest("Hello", null));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.NotEqual("text/event-stream", response.Content.Headers.ContentType?.MediaType);
        Assert.False(response.Headers.Contains("X-Accel-Buffering"));
    }

    [Fact]
    public async Task PostMessages_WithValidRequest_ReturnsChunkAndDoneEvents()
    {
        using var factory = new ConversationEndpointsFactory();
        var conversation = CreateConversation();
        factory.Repository
            .Setup(repository => repository.GetByIdWithMessagesAsync(
                conversation.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(conversation);
        factory.AnthropicService
            .Setup(service => service.StreamClaudeAsync(
                It.IsAny<IReadOnlyList<Message>>(),
                It.IsAny<CancellationToken>()))
            .Returns(StreamChunks("Hello", " world"));
        using var client = factory.CreateClient(CreateClientOptions());

        var response = await client.PostAsJsonAsync(
            $"/api/conversations/{conversation.Id}/messages",
            new SendMessageRequest("Question", null));
        var events = await ReadSseEventsAsync(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/event-stream", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("no", response.Headers.GetValues("X-Accel-Buffering").Single());
        Assert.Equal(["chunk", "chunk", "done"], events.Select(item => item.Name));

        using var donePayload = JsonDocument.Parse(events[^1].Data);
        Assert.Equal(
            "Question",
            donePayload.RootElement
                .GetProperty("userMessage")
                .GetProperty("content")
                .GetString());
        Assert.Equal(
            "Hello world",
            donePayload.RootElement
                .GetProperty("assistantMessage")
                .GetProperty("content")
                .GetString());
    }

    [Fact]
    public async Task PostMessages_WhenAnthropicStreamFails_ReturnsChunkThenErrorEvent()
    {
        using var factory = new ConversationEndpointsFactory();
        var conversation = CreateConversation();
        factory.Repository
            .Setup(repository => repository.GetByIdWithMessagesAsync(
                conversation.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(conversation);
        factory.AnthropicService
            .Setup(service => service.StreamClaudeAsync(
                It.IsAny<IReadOnlyList<Message>>(),
                It.IsAny<CancellationToken>()))
            .Returns(StreamChunkThenThrow());
        using var client = factory.CreateClient(CreateClientOptions());

        var response = await client.PostAsJsonAsync(
            $"/api/conversations/{conversation.Id}/messages",
            new SendMessageRequest("Question", null));
        var events = await ReadSseEventsAsync(response);

        Assert.Equal(["chunk", "error"], events.Select(item => item.Name));
        Assert.DoesNotContain(events, item => item.Name == "done");

        using var errorPayload = JsonDocument.Parse(events[^1].Data);
        Assert.Equal(
            "STREAM_FAILED",
            errorPayload.RootElement
                .GetProperty("error")
                .GetProperty("code")
                .GetString());
        Assert.Equal(
            "Question",
            errorPayload.RootElement
                .GetProperty("userMessage")
                .GetProperty("content")
                .GetString());
    }

    private static readonly DateTime FixedDate =
        new(2026, 7, 19, 14, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Usa HTTPS no servidor em memória para que o middleware de redirecionamento não altere
    /// o status HTTP que cada teste pretende observar.
    /// </summary>
    private static WebApplicationFactoryClientOptions CreateClientOptions()
    {
        return new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost"),
        };
    }

    private static Conversation CreateConversation(
        Guid? id = null,
        string title = "Conversation",
        DateTime? updatedAt = null)
    {
        var date = updatedAt ?? FixedDate;
        return new Conversation
        {
            Id = id ?? Guid.NewGuid(),
            UserId = DefaultUser.Id,
            Title = title,
            CreatedAt = date.AddHours(-1),
            UpdatedAt = date
        };
    }

    private static Message CreateMessage(
        Guid conversationId,
        string role,
        string content,
        DateTime createdAt)
    {
        return new Message
        {
            Id = Guid.NewGuid(),
            ConversationId = conversationId,
            Role = role,
            Content = content,
            CreatedAt = createdAt
        };
    }

    private static MultipartFormDataContent CreateImageMultipart(
        string contentType = "image/png",
        byte[]? bytes = null)
    {
        var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(bytes ?? [137, 80, 78, 71]);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        content.Add(fileContent, "image", "image.png");
        return content;
    }

    private static async Task<List<ParsedSseEvent>> ReadSseEventsAsync(
        HttpResponseMessage response)
    {
        var rawBody = await response.Content.ReadAsStringAsync();
        var normalizedBody = rawBody.Replace("\r\n", "\n", StringComparison.Ordinal);
        var eventBlocks = normalizedBody.Split(
            "\n\n",
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return eventBlocks.Select(block =>
        {
            var lines = block.Split('\n');
            var name = lines.Single(line => line.StartsWith("event: ", StringComparison.Ordinal))[7..];
            var data = string.Join(
                "\n",
                lines.Where(line => line.StartsWith("data: ", StringComparison.Ordinal))
                    .Select(line => line[6..]));
            return new ParsedSseEvent(name, data);
        }).ToList();
    }

    private static async Task<string?> ReadErrorAsync(HttpResponseMessage response)
    {
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return body.RootElement.GetProperty("error").GetString();
    }

    private static void SetupExistingConversation(
        ConversationEndpointsFactory factory,
        Conversation conversation)
    {
        factory.Repository
            .Setup(repository => repository.GetByIdAsync(
                conversation.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(conversation);
    }

    private static void SetupMessagesCacheMiss(ConversationEndpointsFactory factory)
    {
        factory.CacheService
            .Setup(cache => cache.GetAsync<IReadOnlyList<MessageResponse>>(
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<MessageResponse>?)null);
    }

    private static async IAsyncEnumerable<string> StreamChunks(
        params string[] chunks)
    {
        foreach (var chunk in chunks)
        {
            await Task.Yield();
            yield return chunk;
        }
    }

    private static async IAsyncEnumerable<string> StreamChunkThenThrow(
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        yield return "Partial";
        await Task.Yield();
        cancellationToken.ThrowIfCancellationRequested();
        throw new InvalidOperationException("Provider failure");
    }
}
