# Graph Report - C:\Users\Leandro Alves\Desktop\Projetos\Chatbot Project\Chatbot-project\Chatbot  (2026-07-17)

## Corpus Check
- cluster-only mode — file stats not available

## Summary
- 689 nodes · 1071 edges · 45 communities (37 shown, 8 thin omitted)
- Extraction: 96% EXTRACTED · 4% INFERRED · 0% AMBIGUOUS · INFERRED: 39 edges (avg confidence: 0.75)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `34f21bd0`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- IConversationRepository
- dependencies
- compilerOptions
- Domain.Interfaces
- devDependencies
- SendMessageUseCaseTests
- Conversation
- Infrastructure.csproj
- LocalImageStorageService
- api.ts
- Infrastructure.Database.Migrations
- components.json
- compilerOptions
- App.tsx
- .ToSseStreamAsync
- cn
- Dtos.cs
- chat-store.ts
- .ExecuteAsync
- ChatbotDbContext
- LocalImageStorageServiceTests
- http
- MessageList.tsx
- DeleteConversationUseCaseTests
- RenameConversationUseCaseTest
- ValidationFilter
- .StreamClaudeAsync
- .GetByConversationIdAsync
- Message
- ErrorHandlingMiddleware
- ConversationResponse
- tsconfig.json
- StreamEvent
- User
- .GetByConversationIdAsync
- DeleteConversationDialog.tsx
- Sidebar.test.tsx
- format-date.ts
- vite-env.d.ts
- vite.config.ts
- StreamPreparation
- ICollection

## God Nodes (most connected - your core abstractions)
1. `Domain.Interfaces` - 24 edges
2. `Domain.Entities` - 23 edges
3. `Conversation` - 22 edges
4. `compilerOptions` - 21 edges
5. `cn()` - 16 edges
6. `compilerOptions` - 16 edges
7. `Application.DTOs` - 15 edges
8. `Application.UseCases` - 14 edges
9. `SendMessageUseCaseTests` - 14 edges
10. `ChatbotDbContext` - 12 edges

## Surprising Connections (you probably didn't know these)
- `GetMessagesUseCase` --references--> `IConversationRepository`  [EXTRACTED]
  backend/Application/UseCases/GetMessagesUseCase.cs → backend/Domain/Interfaces/IConversationRepository.cs
- `ChatbotDbContext` --references--> `Message`  [EXTRACTED]
  backend/Infrastructure/Database/ChatbotDbContext.cs → backend/Domain/Entities/Message.cs
- `ChatbotDbContext` --references--> `User`  [EXTRACTED]
  backend/Infrastructure/Database/ChatbotDbContext.cs → backend/Domain/Entities/User.cs
- `ChatbotDbContext` --references--> `Conversation`  [EXTRACTED]
  backend/Infrastructure/Database/ChatbotDbContext.cs → backend/Domain/Entities/Conversation.cs
- `UnitOfWork` --references--> `ChatbotDbContext`  [EXTRACTED]
  backend/Infrastructure/Database/UnitOfWork.cs → backend/Infrastructure/Database/ChatbotDbContext.cs

## Import Cycles
- None detected.

## Communities (45 total, 8 thin omitted)

### Community 0 - "IConversationRepository"
Cohesion: 0.05
Nodes (36): Result, ConversationResponse, CreateConversationUseCase, CancellationToken, Task, DeleteConversationUseCase, CancellationToken, Guid (+28 more)

### Community 1 - "dependencies"
Cohesion: 0.05
Nodes (41): @base-ui/react, class-variance-authority, clsx, @fontsource-variable/geist, dependencies, @base-ui/react, class-variance-authority, clsx (+33 more)

### Community 2 - "compilerOptions"
Cohesion: 0.05
Nodes (40): compilerOptions, allowArbitraryExtensions, allowImportingTsExtensions, composite, erasableSyntaxOnly, jsx, lib, module (+32 more)

### Community 3 - "Domain.Interfaces"
Cohesion: 0.13
Nodes (15): StreamPreparation, Guid, string, DefaultUser, Infrastructure.Repositories, Application.DTOs, Tests.Unit.UseCases, WebApi.Endpoints (+7 more)

### Community 4 - "devDependencies"
Cohesion: 0.05
Nodes (39): eslint, eslint-config-prettier, @eslint/js, eslint-plugin-react-hooks, eslint-plugin-react-refresh, devDependencies, eslint, eslint-config-prettier (+31 more)

### Community 5 - "SendMessageUseCaseTests"
Cohesion: 0.14
Nodes (21): ChunkOrError, SendMessageUseCase, CancellationToken, Guid, IAsyncEnumerable, IReadOnlyList, IUnitOfWork, Message (+13 more)

### Community 6 - "Conversation"
Cohesion: 0.12
Nodes (15): DateTime, Guid, Message, Conversation, CancellationToken, Guid, IReadOnlyList, Task (+7 more)

### Community 7 - "Infrastructure.csproj"
Cohesion: 0.08
Nodes (23): net10.0, Microsoft.NET.Sdk, net10.0, Microsoft.NET.Sdk, WebApi, net10.0, Microsoft.EntityFrameworkCore.Design (10.0.0), Anthropic (12.35.1) (+15 more)

### Community 8 - "LocalImageStorageService"
Cohesion: 0.10
Nodes (16): string, ImageAttachmentRules, CancellationToken, Guid, Stream, Task, LocalImageStorageService, Fact (+8 more)

### Community 9 - "api.ts"
Cohesion: 0.14
Nodes (20): createConversation(), deleteConversation(), getConversations(), getMessages(), HTTP_ERROR_MESSAGES, parseSseBlock(), renameConversation(), request() (+12 more)

### Community 10 - "Infrastructure.Database.Migrations"
Cohesion: 0.09
Nodes (13): MigrationBuilder, ModelBuilder, InitialCreate, InitialCreate, MigrationBuilder, ModelBuilder, AddValueGeneratedNeverToIds, AddValueGeneratedNeverToIds (+5 more)

### Community 11 - "components.json"
Cohesion: 0.09
Nodes (21): aliases, components, hooks, lib, ui, utils, iconLibrary, menuAccent (+13 more)

### Community 12 - "compilerOptions"
Cohesion: 0.10
Nodes (20): compilerOptions, allowImportingTsExtensions, composite, erasableSyntaxOnly, lib, module, moduleDetection, noEmit (+12 more)

### Community 13 - "App.tsx"
Cohesion: 0.15
Nodes (10): App(), ChatHeader(), ChatInput(), ChatInputProps, EmptyState(), ErrorBanner(), ErrorBannerProps, useChatStore (+2 more)

### Community 14 - ".ToSseStreamAsync"
Cohesion: 0.13
Nodes (14): SendMessageResponse, CancellationToken, Guid, Stream, Task, IImageStorageService, CancellationToken, IAsyncEnumerable (+6 more)

### Community 15 - "cn"
Cohesion: 0.20
Nodes (13): Avatar(), AvatarBadge(), AvatarFallback(), AvatarGroup(), AvatarGroupCount(), AvatarImage(), Button(), buttonVariants (+5 more)

### Community 16 - "Dtos.cs"
Cohesion: 0.17
Nodes (10): AbstractValidator, CreateConversationRequest, MessageResponse, RenameConversationRequest, SendMessageRequest, CreateConversationRequestValidator, RenameConversationRequestValidator, SendMessageRequestValidator (+2 more)

### Community 17 - "chat-store.ts"
Cohesion: 0.20
Nodes (9): api, ApiError, ChatState, buildMessage(), buildSendMessageResponse(), createControlledStream(), Deferred, deferredPromise() (+1 more)

### Community 18 - ".ExecuteAsync"
Cohesion: 0.27
Nodes (7): CancellationToken, Guid, IReadOnlyList, Task, Fact, Task, GetMessagesUseCaseTests

### Community 19 - "ChatbotDbContext"
Cohesion: 0.27
Nodes (6): ModelBuilder, ChatbotDbContext, ChatbotDbContextFactory, DbContext, DbSet, IDesignTimeDbContextFactory

### Community 20 - "LocalImageStorageServiceTests"
Cohesion: 0.42
Nodes (4): Fact, Task, LocalImageStorageServiceTests, Tests.Integration.ExternalServices

### Community 21 - "http"
Cohesion: 0.20
Nodes (9): ASPNETCORE_ENVIRONMENT, applicationUrl, commandName, dotnetRunMessages, environmentVariables, launchBrowser, profiles, http (+1 more)

### Community 22 - "MessageList.tsx"
Cohesion: 0.29
Nodes (6): MessageBubble(), MessageBubbleProps, MessageList(), TypingIndicator(), buildMessage(), renderMessageBubble()

### Community 23 - "DeleteConversationUseCaseTests"
Cohesion: 0.47
Nodes (4): Fact, Mock, Task, DeleteConversationUseCaseTests

### Community 24 - "RenameConversationUseCaseTest"
Cohesion: 0.47
Nodes (4): Fact, Mock, Task, RenameConversationUseCaseTest

### Community 25 - "ValidationFilter"
Cohesion: 0.22
Nodes (7): ValidationFilter, WebApi.Filters, EndpointFilterDelegate, EndpointFilterInvocationContext, IEndpointFilter, IValidator, ValueTask

### Community 26 - ".StreamClaudeAsync"
Cohesion: 0.25
Nodes (7): AnthropicClient, CancellationToken, IAsyncEnumerable, IReadOnlyList, IAnthropicService, string, AnthropicService

### Community 27 - ".GetByConversationIdAsync"
Cohesion: 0.25
Nodes (7): GetMessagesUseCase, IMessageRepository, CancellationToken, Guid, IReadOnlyList, Task, MessageRepository

### Community 28 - "Message"
Cohesion: 0.25
Nodes (6): DateTime, Guid, Message, CancellationToken, IAsyncEnumerable, IReadOnlyList

### Community 29 - "ErrorHandlingMiddleware"
Cohesion: 0.25
Nodes (6): Task, ErrorHandlingMiddleware, WebApi.Middleware, HttpContext, ILogger, RequestDelegate

### Community 30 - "ConversationResponse"
Cohesion: 0.39
Nodes (6): ConversationListItem(), ConversationListItemProps, buildConversation(), renderItem(), RenderOptions, ConversationResponse

### Community 31 - "tsconfig.json"
Cohesion: 0.29
Nodes (6): compilerOptions, paths, files, ./src/*, @/*, references

### Community 33 - "User"
Cohesion: 0.40
Nodes (4): DateTime, Guid, ICollection, User

### Community 34 - ".GetByConversationIdAsync"
Cohesion: 0.40
Nodes (4): CancellationToken, Guid, IReadOnlyList, Task

## Knowledge Gaps
- **161 isolated node(s):** `WebApi.Filters`, `WebApi.Middleware`, `$schema`, `commandName`, `dotnetRunMessages` (+156 more)
  These have ≤1 connection - possible missing edges or undocumented components.
- **8 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `Conversation` connect `Conversation` to `IConversationRepository`, `SendMessageUseCaseTests`, `ChatbotDbContext`, `DeleteConversationUseCaseTests`, `RenameConversationUseCaseTest`?**
  _High betweenness centrality (0.056) - this node is a cross-community bridge._
- **Why does `Domain.Interfaces` connect `Domain.Interfaces` to `IConversationRepository`, `.ToSseStreamAsync`?**
  _High betweenness centrality (0.049) - this node is a cross-community bridge._
- **Why does `ChatbotDbContext` connect `ChatbotDbContext` to `IConversationRepository`, `User`, `Domain.Interfaces`, `Conversation`, `.GetByConversationIdAsync`, `Message`?**
  _High betweenness centrality (0.038) - this node is a cross-community bridge._
- **What connects `WebApi.Filters`, `WebApi.Middleware`, `$schema` to the rest of the system?**
  _162 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `IConversationRepository` be split into smaller, more focused modules?**
  _Cohesion score 0.05152394775036284 - nodes in this community are weakly interconnected._
- **Should `dependencies` be split into smaller, more focused modules?**
  _Cohesion score 0.047619047619047616 - nodes in this community are weakly interconnected._
- **Should `compilerOptions` be split into smaller, more focused modules?**
  _Cohesion score 0.05 - nodes in this community are weakly interconnected._