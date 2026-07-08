# Project Architecture

## High Level Overview

Frontend (React/TypeScript) comunica via REST HTTP com Backend (ASP.NET Core). Backend orquestra lógica de negócio, persiste em PostgreSQL, chama Anthropic API, cachea em Redis.

Separação clara entre camadas. Frontend é UI pura. Backend contém toda lógica. Database é fonte única de verdade. Redis é otimização transparente.

## Backend Architecture Clean Architecture

Folder Structure (em `backend/`):

backend/Domain
  Entities
    Conversation.cs
    Message.cs
    User.cs
  Interfaces
    IConversationRepository.cs
    IAnthropicService.cs

backend/Application
  UseCases
    CreateConversationUseCase.cs
    SendMessageUseCase.cs
  Services
    ConversationService.cs
  DTOs
    CreateConversationRequest.cs
    SendMessageResponse.cs

backend/Infrastructure
  Repositories
    ConversationRepository.cs
    MessageRepository.cs
  ExternalServices
    AnthropicService.cs
  Database
    ChatbotDbContext.cs
    Migrations

backend/WebApi
  Endpoints
    ConversationEndpoints.cs
    MessageEndpoints.cs
  Middleware
    ErrorHandlingMiddleware.cs
  Program.cs
  appsettings.json

Responsabilidades por camada:

Domain Layer
Entities puras contêm regras de negócio. Sem dependências de frameworks. Nenhuma referência a database, HTTP ou serviços externos. Lógica de validação encapsulada.

Conversation entity sabe como adicionar mensagem respeitando regras. Message entity sabe sua estrutura. Sem efeitos colaterais.

Application Layer
Use cases orquestram fluxo de negócio. Chamam Domain entities. Usam Repository abstratas para persistência. Não sabem de database específico.

SendMessageUseCase recebe mensagem texto. Valida com Fluent Validation. Cria Message entity. Chama AnthropicService. Persiste via repository. Retorna Result com sucesso ou erro.

Infrastructure Layer
Implementa abstrações de Domain. ConversationRepository implementa IConversationRepository. Usa Entity Framework Core com PostgreSQL. AnthropicService implementa IAnthropicService. Chama API real da Anthropic.

Database queries ficam aqui. Cache invalidation fica aqui. Nenhuma lógica de negócio em Infrastructure.

WebApi Layer
Endpoints HTTP (Minimal APIs). Validam request. Chamam use cases. Retornam respostas JSON. Tratam erros globais. Nenhuma lógica de negócio aqui.

POST /conversations/{id}/messages recebe JSON. Valida estrutura. Chama SendMessageUseCase. Retorna resultado ou erro.

## Data Flow Uma Mensagem

1. Frontend
User digita mensagem no input. Clica send. Frontend faz POST /api/conversations/{id}/messages com JSON: content e imageUrl.

2. WebApi Layer
Endpoint valida JSON estrutura. Desserializa para SendMessageRequest DTO. Chama Fluent Validator. Se inválido, retorna 400 com erro.

3. Application Layer
SendMessageUseCase recebe request. Valida conteúdo (não vazio, length). Carrega Conversation do repository. Se não existe, retorna erro.

4. Domain Layer
Conversation entity adiciona nova Message. Validações de negócio executam aqui.

5. Infrastructure Layer
ConversationRepository chama EF Core. SaveAsync grava em PostgreSQL. Transaction garante integridade.

6. External Service
AnthropicService faz HTTP POST para api.anthropic.com com histórico acumulado. Claude processa. Retorna resposta.

7. Persistence
Nova Message assistente criada. Conversão salva ambas (user e assistant). Redis cache invalida.

8. Response
Response JSON retorna com ambas as mensagens. Frontend recebe 200 OK.

9. Frontend
React atualiza Zustand store. Componentes re-renderizam. Novas mensagens aparecem na UI.

## Frontend Architecture

Component Hierarchy:

App
  ChatContainer
    ConversationSidebar
      ConversationList
      ConversationItem
    ChatWindow
      MessageList
        MessageItem
      InputForm
      LoadingIndicator

State Management:
Zustand store centraliza:
conversations: array de conversations com metadata
messages: messages da conversation atual
loading: boolean durante requisição
error: string com erro se houver
selectedConversationId: UUID da conversation aberta

Actions:
createConversation(): cria nova conversation
loadMessages(id): carrega mensagens via API
sendMessage(content, imageUrl): envia e recebe resposta
deleteConversation(id): deleta conversation
renameConversation(id, title): renomeia

Services:
API client axios wrapper em src/services/api.ts
Métodos: createConversation(), sendMessage(), loadMessages(), etc
Trata erros HTTP. Retry logic se necessário. Logging de requisições.

## Database Schema

Tabelas:

Users
id UUID primary key
email string unique
created_at timestamp

Conversations
id UUID primary key
user_id UUID foreign key
title string
created_at timestamp
updated_at timestamp

Messages
id UUID primary key
conversation_id UUID foreign key
role enum (user, assistant)
content text
image_url string nullable
created_at timestamp

Relacionamentos:
User tem múltiplas Conversations (one to many)
Conversation tem múltiplas Messages (one to many)
Delete User cascata elimina Conversations e Messages

Índices:
idx_conversations_user_id para queries por user
idx_messages_conversation_id para carregamento rápido de histórico
idx_messages_created_at para ordenação

## Communication Flow Endpoints

POST /api/conversations
Request: CreateConversationRequest { title }
Response 201: ConversationResponse { id, title, createdAt, updatedAt }

GET /api/conversations
Response 200: array ConversationResponse

GET /api/conversations/{id}/messages
Response 200: array MessageResponse { id, role, content, imageUrl, createdAt }

POST /api/conversations/{id}/messages
Request: SendMessageRequest { content, imageUrl }
Response 200: SendMessageResponse { userMessage, assistantMessage }

DELETE /api/conversations/{id}
Response 204: No content

PATCH /api/conversations/{id}
Request: UpdateConversationRequest { title }
Response 200: ConversationResponse

Todos endpoints retornam erro 400 se validação falha. 404 se recurso não existe. 500 se erro interno.

## Error Handling

Application Layer usa Result<T> pattern. Nunca lança exception para fluxo normal.

public class Result<T>
{
  public bool IsSuccess { get; set; }
  public T Value { get; set; }
  public string Error { get; set; }
}

Use case retorna Result.Success(value) ou Result.Failure(error). Endpoint checa IsSuccess. Se false, retorna BadRequest ou erro apropriado.

Exceptions apenas para erros inesperados (null references, database connection broken). Middleware global trata e retorna 500.

## Logging Strategy

Serilog estruturado com campos contexto:
_logger.LogInformation("Message sent for conversation {ConversationId} took {Duration}ms", conversationId, duration)

Logs incluem:
Operation name
User/Conversation ID
Duration em milissegundos
Status code
Error se houver

Development: Console sink com nível Debug. Production: File sink com nível Information.

Nunca loggr:
Senhas
API keys
Dados sensíveis de user
Full stack traces ao cliente

## Caching Strategy

Redis em Sprint 3+

Cache conversations recentes 30 minutos. Cache messages da conversation aberta 1 hora. TTL automático.

Invalidação:
Ao criar nova conversation, invalida cache conversations
Ao enviar nova message, invalida cache messages dessa conversation

Fallback: Se Redis down, continue funcionando sem cache. Apenas mais lento.

## Security

API Key da Anthropic: environment variable, nunca em código
Input validation: Fluent Validation em application layer
CORS: RestritO ao frontend origin específico
Rate limiting: Middleware protege API
HTTPS: Forçado em produção
Secrets: Environment variables em Render/Vercel
No hardcoded configs
Database passwords em env var

## Performance Considerations

Database indexes em conversation e message queries
EF Core tracking disabled para read-only queries
Pagination de histórico futuro
Connection pooling automático
Redis cache reduz database load
Streaming de respostas para UX responsiva
Async/await em todas operações I/O
Query optimization com query plans
