using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

using Infrastructure.ExternalServices;
using DomainMessage = Domain.Entities.Message;

namespace Tests.Unit.Infrastructure;

/// <summary>
/// Verifica a configuração e o contrato de streaming de AnthropicService através de um
/// transporte HTTP determinístico, sem efetuar pedidos à API externa.
/// </summary>
public class AnthropicServiceTests
{
    private const string MESSAGE_START_EVENT =
        "event: message_start\n" +
        "data: {\"type\":\"message_start\",\"message\":{\"id\":\"msg_1\",\"type\":\"message\",\"role\":\"assistant\",\"content\":[],\"model\":\"claude-haiku-4-5\",\"usage\":{\"input_tokens\":1,\"output_tokens\":0}}}\n\n";

    private const string MESSAGE_STOP_EVENT =
        "event: message_stop\n" +
        "data: {\"type\":\"message_stop\"}\n\n";

    /// <summary>
    /// Devolve respostas Anthropic previamente definidas e captura o request enviado para
    /// permitir validar o contrato produzido pelo serviço.
    /// </summary>
    private sealed class FakeAnthropicHttpMessageHandler : HttpMessageHandler
    {
        private readonly string _sseBody;
        private readonly HttpStatusCode _statusCode;

        public FakeAnthropicHttpMessageHandler(
            string sseBody,
            HttpStatusCode statusCode = HttpStatusCode.OK)
        {
            _sseBody = sseBody;
            _statusCode = statusCode;
        }

        public string? CapturedRequestBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            CapturedRequestBody = request.Content is null
                ? null
                : await request.Content.ReadAsStringAsync(cancellationToken);

            var response = new HttpResponseMessage(_statusCode)
            {
                Content = new StringContent(_sseBody, Encoding.UTF8)
            };
            response.Content.Headers.ContentType = new MediaTypeHeaderValue("text/event-stream");

            return response;
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithMissingApiKey_ThrowsInvalidOperationException(string? apiKey)
    {
        var configuration = CreateConfiguration(apiKey);

        var exception = Assert.Throws<InvalidOperationException>(
            () => new AnthropicService(configuration));

        Assert.Contains("ANTHROPIC_API_KEY", exception.Message);
    }

    [Fact]
    public async Task StreamClaudeAsync_WithTextDeltaEvents_YieldsEachChunkOfText()
    {
        const string sseBody =
            MESSAGE_START_EVENT +
            "event: content_block_start\n" +
            "data: {\"type\":\"content_block_start\",\"index\":0,\"content_block\":{\"type\":\"text\",\"text\":\"\"}}\n\n" +
            "event: content_block_delta\n" +
            "data: {\"type\":\"content_block_delta\",\"index\":0,\"delta\":{\"type\":\"text_delta\",\"text\":\"Olá\"}}\n\n" +
            "event: content_block_delta\n" +
            "data: {\"type\":\"content_block_delta\",\"index\":0,\"delta\":{\"type\":\"text_delta\",\"text\":\" mundo\"}}\n\n" +
            "event: content_block_stop\n" +
            "data: {\"type\":\"content_block_stop\",\"index\":0}\n\n" +
            MESSAGE_STOP_EVENT;

        var handler = new FakeAnthropicHttpMessageHandler(sseBody);
        using var httpClient = new HttpClient(handler);
        var service = CreateService(httpClient);

        var chunks = await CollectAsync(service.StreamClaudeAsync(
            [CreateMessage("user", "Olá")],
            CancellationToken.None));

        Assert.Equal(["Olá", " mundo"], chunks);
    }

    [Fact]
    public async Task StreamClaudeAsync_WithNonTextEvents_SkipsThemWithoutYielding()
    {
        const string sseBody =
            MESSAGE_START_EVENT +
            "event: content_block_start\n" +
            "data: {\"type\":\"content_block_start\",\"index\":0,\"content_block\":{\"type\":\"text\",\"text\":\"\"}}\n\n" +
            "event: content_block_stop\n" +
            "data: {\"type\":\"content_block_stop\",\"index\":0}\n\n" +
            MESSAGE_STOP_EVENT;

        var handler = new FakeAnthropicHttpMessageHandler(sseBody);
        using var httpClient = new HttpClient(handler);
        var service = CreateService(httpClient);

        var chunks = await CollectAsync(service.StreamClaudeAsync(
            [CreateMessage("user", "Pergunta")],
            CancellationToken.None));

        Assert.Empty(chunks);
    }

    [Fact]
    public async Task StreamClaudeAsync_WithUserAndAssistantMessages_MapsRolesCorrectly()
    {
        var handler = new FakeAnthropicHttpMessageHandler(
            MESSAGE_START_EVENT + MESSAGE_STOP_EVENT);
        using var httpClient = new HttpClient(handler);
        var service = CreateService(httpClient);
        var messages = new[]
        {
            CreateMessage("user", "Pergunta"),
            CreateMessage("assistant", "Resposta anterior")
        };

        await CollectAsync(service.StreamClaudeAsync(messages, CancellationToken.None));

        Assert.NotNull(handler.CapturedRequestBody);
        using var request = JsonDocument.Parse(handler.CapturedRequestBody);
        var requestMessages = request.RootElement.GetProperty("messages");

        Assert.Equal("user", requestMessages[0].GetProperty("role").GetString());
        Assert.Equal("assistant", requestMessages[1].GetProperty("role").GetString());
    }

    [Fact]
    public async Task StreamClaudeAsync_WithConfiguredModel_SendsConfiguredModel()
    {
        var handler = new FakeAnthropicHttpMessageHandler(
            MESSAGE_START_EVENT + MESSAGE_STOP_EVENT);
        using var httpClient = new HttpClient(handler);
        var service = CreateService(httpClient, model: "configured-model");

        await CollectAsync(service.StreamClaudeAsync(
            [CreateMessage("user", "Pergunta")],
            CancellationToken.None));

        Assert.NotNull(handler.CapturedRequestBody);
        using var request = JsonDocument.Parse(handler.CapturedRequestBody);

        Assert.Equal(
            "configured-model",
            request.RootElement.GetProperty("model").GetString());
    }

    private static AnthropicService CreateService(
        HttpClient httpClient,
        string model = "claude-haiku-4-5")
    {
        var configuration = CreateConfiguration("sk-ant-fake-key", model);
        return new AnthropicService(configuration, httpClient);
    }

    private static IConfiguration CreateConfiguration(
        string? apiKey,
        string model = "claude-haiku-4-5")
    {
        var settings = new Dictionary<string, string?>
        {
            ["ANTHROPIC_API_KEY"] = apiKey,
            ["Anthropic:Model"] = model
        };

        return new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();
    }

    private static DomainMessage CreateMessage(string role, string content)
    {
        return new DomainMessage
        {
            Id = Guid.NewGuid(),
            ConversationId = Guid.NewGuid(),
            Role = role,
            Content = content,
            CreatedAt = new DateTime(2026, 7, 19, 14, 0, 0, DateTimeKind.Utc)
        };
    }

    private static async Task<List<string>> CollectAsync(IAsyncEnumerable<string> stream)
    {
        var chunks = new List<string>();

        await foreach (var chunk in stream)
        {
            chunks.Add(chunk);
        }

        return chunks;
    }
}
