# Clean Architecture Guide

## Folder Structure

backend/Domain
  Entities/
    Conversation.cs
    Message.cs
    User.cs
  Interfaces/
    IConversationRepository.cs
    IMessageRepository.cs
    IAnthropicService.cs

backend/Application
  UseCases/
    CreateConversationUseCase.cs
    SendMessageUseCase.cs
  Services/
    ConversationService.cs
  DTOs/
    CreateConversationRequest.cs
    SendMessageRequest.cs

backend/Infrastructure
  Repositories/
    ConversationRepository.cs
    MessageRepository.cs
  ExternalServices/
    AnthropicService.cs
  Database/
    ChatbotDbContext.cs

backend/WebApi
  Endpoints/
    ConversationEndpoints.cs
    MessageEndpoints.cs
  Middleware/
    ErrorHandlingMiddleware.cs
  Program.cs

backend/Tests
  Unit/
    UseCases/
      CreateConversationUseCaseTests.cs
  Integration/
    Endpoints/
      ConversationEndpointsTests.cs

## Domain Layer

Contém entidades puras. Sem dependências de frameworks. Regras de negócio encapsuladas.

public class Conversation
{
  public Guid Id { get; set; }
  public string Title { get; set; }
  public DateTime CreatedAt { get; set; }
  public ICollection<Message> Messages { get; set; }

  public void AddMessage(string role, string content)
  {
    // Validação de negócio aqui
    Messages.Add(new Message { Role = role, Content = content });
  }
}

## Application Layer

Use Cases orquestram fluxo. Chamam Domain. Usam Repository abstrato.

public class SendMessageUseCase
{
  private readonly IConversationRepository _repository;
  private readonly IAnthropicService _anthropic;

  public async Task<Result<SendMessageResponse>> Execute(Guid conversationId, string userMessage)
  {
    var conversation = await _repository.GetById(conversationId);
    if (conversation is null) return Result.Failure("Not found");

    conversation.AddMessage("user", userMessage);
    var response = await _anthropic.CallClaude(conversation.Messages);
    conversation.AddMessage("assistant", response);

    await _repository.SaveAsync(conversation);
    return Result.Success(new SendMessageResponse { ... });
  }
}

## Infrastructure Layer

Implementa abstrações de Domain. Chama bancos de dados e APIs externas.

public class ConversationRepository : IConversationRepository
{
  private readonly ChatbotDbContext _context;

  public async Task<Conversation> GetById(Guid id)
  {
    return await _context.Conversations
      .Include(c => c.Messages)
      .FirstOrDefaultAsync(c => c.Id == id);
  }
}

## WebApi Layer

Controllers/Endpoints expõem HTTP. Validam input. Chamam Use Cases. Retornam respostas.

app.MapPost("/conversations/{id}/messages", async (Guid id, SendMessageRequest request) =>
{
  var useCase = new SendMessageUseCase(...);
  var result = await useCase.Execute(id, request.Content);
  return result.IsSuccess ? Results.Ok(result.Value) : Results.BadRequest(result.Error);
});

## Dependency Injection

Program.cs registra todas as dependências.

builder.Services.AddScoped<IConversationRepository, ConversationRepository>();
builder.Services.AddScoped<SendMessageUseCase>();
builder.Services.AddScoped<IAnthropicService, AnthropicService>();

## Data Flow

User Request -> WebApi Endpoint -> Validate Input -> Use Case -> Repository -> Database -> Return Result

Cada camada tem responsabilidade clara. Inversão de dependência: camadas externas dependem de abstrações de Domain.

## Testing Strategy

Domain: Testes sem mocks, lógica pura.
Application: Testes com mocks de Repository.
Infrastructure: Testes com database em memória.
WebApi: Testes de integração com servidor em memória.

## Error Handling

Result<T> pattern: Success ou Failure, nunca exceções para fluxo normal.

public class Result<T>
{
  public bool IsSuccess { get; set; }
  public T Value { get; set; }
  public string Error { get; set; }
}

Exceções apenas para erros inesperados. Infrastructure trata e retorna Result.

## SOLID Principles

Single Responsibility: Cada classe faz uma coisa. Open/Closed: Extensível via herança/interfaces. Liskov: Implementações substituíveis. Interface Segregation: Interfaces específicas. Dependency Inversion: Dependência em abstrações.
