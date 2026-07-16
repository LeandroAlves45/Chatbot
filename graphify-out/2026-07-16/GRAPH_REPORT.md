# Graph Report - C:\Users\Leandro Alves\Desktop\Projetos\Chatbot Project\Chatbot-project\Chatbot  (2026-07-16)

## Corpus Check
- cluster-only mode — file stats not available

## Summary
- 692 nodes · 1098 edges · 39 communities (32 shown, 7 thin omitted)
- Extraction: 96% EXTRACTED · 4% INFERRED · 0% AMBIGUOUS · INFERRED: 39 edges (avg confidence: 0.75)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `965d020a`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- Conversation
- .ExecuteAsync
- ChatbotDbContext
- dependencies
- compilerOptions
- Domain.Interfaces
- devDependencies
- SendMessageUseCaseTests
- Infrastructure.csproj
- LocalImageStorageService
- chat-store.ts
- Infrastructure.Database.Migrations
- components.json
- api.ts
- compilerOptions
- .ToSseStreamAsync
- cn
- ConversationTests
- api.ts
- RenameConversationUseCaseTest
- Sidebar.tsx
- LocalImageStorageServiceTests
- http
- DeleteConversationUseCaseTests
- ValidationFilter
- chat-stores.test.ts
- ErrorHandlingMiddleware
- MessageBubble.tsx
- tsconfig.json
- StreamEvent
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
7. `useChatStore` - 16 edges
8. `Application.DTOs` - 15 edges
9. `Application.UseCases` - 14 edges
10. `SendMessageUseCaseTests` - 14 edges

## Surprising Connections (you probably didn't know these)
- `GetConversationsUseCase` --references--> `IConversationRepository`  [EXTRACTED]
  backend/Application/UseCases/GetConversationsUseCase.cs → backend/Domain/Interfaces/IConversationRepository.cs
- `GetMessagesUseCase` --references--> `IConversationRepository`  [EXTRACTED]
  backend/Application/UseCases/GetMessagesUseCase.cs → backend/Domain/Interfaces/IConversationRepository.cs
- `ChatbotDbContext` --references--> `Conversation`  [EXTRACTED]
  backend/Infrastructure/Database/ChatbotDbContext.cs → backend/Domain/Entities/Conversation.cs
- `UnitOfWork` --references--> `ChatbotDbContext`  [EXTRACTED]
  backend/Infrastructure/Database/UnitOfWork.cs → backend/Infrastructure/Database/ChatbotDbContext.cs
- `ChatHeader()` --calls--> `useChatStore`  [EXTRACTED]
  frontend/src/components/chat/ChatHeader.tsx → frontend/src/stores/chat-store.ts

## Import Cycles
- None detected.

## Communities (39 total, 7 thin omitted)

### Community 0 - "Conversation"
Cohesion: 0.06
Nodes (34): CreateConversationUseCase, CancellationToken, Task, DeleteConversationUseCase, CancellationToken, Guid, IUnitOfWork, Task (+26 more)

### Community 1 - ".ExecuteAsync"
Cohesion: 0.06
Nodes (29): AbstractValidator, Result, ConversationResponse, CreateConversationRequest, MessageResponse, RenameConversationRequest, SendMessageRequest, GetConversationsUseCase (+21 more)

### Community 2 - "ChatbotDbContext"
Cohesion: 0.05
Nodes (34): AnthropicClient, GetMessagesUseCase, DateTime, Guid, Message, DateTime, Guid, ICollection (+26 more)

### Community 3 - "dependencies"
Cohesion: 0.05
Nodes (41): @base-ui/react, class-variance-authority, clsx, @fontsource-variable/geist, dependencies, @base-ui/react, class-variance-authority, clsx (+33 more)

### Community 4 - "compilerOptions"
Cohesion: 0.05
Nodes (40): compilerOptions, allowArbitraryExtensions, allowImportingTsExtensions, composite, erasableSyntaxOnly, jsx, lib, module (+32 more)

### Community 5 - "Domain.Interfaces"
Cohesion: 0.13
Nodes (15): StreamPreparation, Guid, string, DefaultUser, Infrastructure.Repositories, Application.DTOs, Tests.Unit.UseCases, WebApi.Endpoints (+7 more)

### Community 6 - "devDependencies"
Cohesion: 0.05
Nodes (39): eslint, eslint-config-prettier, @eslint/js, eslint-plugin-react-hooks, eslint-plugin-react-refresh, devDependencies, eslint, eslint-config-prettier (+31 more)

### Community 7 - "SendMessageUseCaseTests"
Cohesion: 0.14
Nodes (21): ChunkOrError, SendMessageUseCase, CancellationToken, Guid, IAsyncEnumerable, IReadOnlyList, IUnitOfWork, Message (+13 more)

### Community 8 - "Infrastructure.csproj"
Cohesion: 0.08
Nodes (23): net10.0, Microsoft.NET.Sdk, net10.0, Microsoft.NET.Sdk, WebApi, net10.0, Microsoft.EntityFrameworkCore.Design (10.0.0), Anthropic (12.35.1) (+15 more)

### Community 9 - "LocalImageStorageService"
Cohesion: 0.10
Nodes (16): string, ImageAttachmentRules, CancellationToken, Guid, Stream, Task, LocalImageStorageService, Fact (+8 more)

### Community 10 - "chat-store.ts"
Cohesion: 0.14
Nodes (13): App(), ChatHeader(), ChatInput(), ChatInputProps, EmptyState(), ErrorBanner(), ErrorBannerProps, MessageList() (+5 more)

### Community 11 - "Infrastructure.Database.Migrations"
Cohesion: 0.09
Nodes (13): MigrationBuilder, ModelBuilder, InitialCreate, InitialCreate, MigrationBuilder, ModelBuilder, AddValueGeneratedNeverToIds, AddValueGeneratedNeverToIds (+5 more)

### Community 12 - "components.json"
Cohesion: 0.09
Nodes (21): aliases, components, hooks, lib, ui, utils, iconLibrary, menuAccent (+13 more)

### Community 13 - "api.ts"
Cohesion: 0.16
Nodes (15): createConversation(), deleteConversation(), getConversations(), getMessages(), HTTP_ERROR_MESSAGES, parseSseBlock(), renameConversation(), request() (+7 more)

### Community 14 - "compilerOptions"
Cohesion: 0.10
Nodes (20): compilerOptions, allowImportingTsExtensions, composite, erasableSyntaxOnly, lib, module, moduleDetection, noEmit (+12 more)

### Community 15 - ".ToSseStreamAsync"
Cohesion: 0.13
Nodes (14): SendMessageResponse, CancellationToken, Guid, Stream, Task, IImageStorageService, CancellationToken, IAsyncEnumerable (+6 more)

### Community 16 - "cn"
Cohesion: 0.20
Nodes (13): Avatar(), AvatarBadge(), AvatarFallback(), AvatarGroup(), AvatarGroupCount(), AvatarImage(), Button(), buttonVariants (+5 more)

### Community 17 - "ConversationTests"
Cohesion: 0.32
Nodes (3): DateTime, Fact, ConversationTests

### Community 18 - "api.ts"
Cohesion: 0.26
Nodes (9): ConversationListItem(), ConversationListItemProps, buildConversation(), renderItem(), RenderOptions, ConversationResponse, CreateConversationRequest, RenameConversationRequest (+1 more)

### Community 19 - "RenameConversationUseCaseTest"
Cohesion: 0.35
Nodes (6): RenameConversationUseCase, IUnitOfWork, Fact, Mock, Task, RenameConversationUseCaseTest

### Community 20 - "Sidebar.tsx"
Cohesion: 0.25
Nodes (5): TypingIndicator(), DeleteConversationDialog(), DeleteConversationDialogProps, Logo(), LogoProps

### Community 21 - "LocalImageStorageServiceTests"
Cohesion: 0.42
Nodes (4): Fact, Task, LocalImageStorageServiceTests, Tests.Integration.ExternalServices

### Community 22 - "http"
Cohesion: 0.20
Nodes (9): ASPNETCORE_ENVIRONMENT, applicationUrl, commandName, dotnetRunMessages, environmentVariables, launchBrowser, profiles, http (+1 more)

### Community 23 - "DeleteConversationUseCaseTests"
Cohesion: 0.47
Nodes (4): Fact, Mock, Task, DeleteConversationUseCaseTests

### Community 24 - "ValidationFilter"
Cohesion: 0.22
Nodes (7): ValidationFilter, WebApi.Filters, EndpointFilterDelegate, EndpointFilterInvocationContext, IEndpointFilter, IValidator, ValueTask

### Community 25 - "chat-stores.test.ts"
Cohesion: 0.33
Nodes (7): StreamCallbacks, buildMessage(), buildSendMessageResponse(), createControlledStream(), Deferred, deferredPromise(), SendMessageResponse

### Community 26 - "ErrorHandlingMiddleware"
Cohesion: 0.25
Nodes (6): Task, ErrorHandlingMiddleware, WebApi.Middleware, HttpContext, ILogger, RequestDelegate

### Community 27 - "MessageBubble.tsx"
Cohesion: 0.39
Nodes (6): MessageBubble(), MessageBubbleProps, ChatState, buildMessage(), renderMessageBubble(), MessageResponse

### Community 28 - "tsconfig.json"
Cohesion: 0.29
Nodes (6): compilerOptions, paths, files, ./src/*, @/*, references

## Knowledge Gaps
- **161 isolated node(s):** `WebApi.Filters`, `WebApi.Middleware`, `$schema`, `commandName`, `dotnetRunMessages` (+156 more)
  These have ≤1 connection - possible missing edges or undocumented components.
- **7 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `Conversation` connect `Conversation` to `ChatbotDbContext`, `SendMessageUseCaseTests`, `ConversationTests`, `RenameConversationUseCaseTest`, `DeleteConversationUseCaseTests`?**
  _High betweenness centrality (0.055) - this node is a cross-community bridge._
- **Why does `Domain.Interfaces` connect `Domain.Interfaces` to `Conversation`, `.ToSseStreamAsync`?**
  _High betweenness centrality (0.048) - this node is a cross-community bridge._
- **Why does `ChatbotDbContext` connect `ChatbotDbContext` to `Conversation`, `Domain.Interfaces`?**
  _High betweenness centrality (0.037) - this node is a cross-community bridge._
- **What connects `WebApi.Filters`, `WebApi.Middleware`, `$schema` to the rest of the system?**
  _162 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Conversation` be split into smaller, more focused modules?**
  _Cohesion score 0.058673469387755105 - nodes in this community are weakly interconnected._
- **Should `.ExecuteAsync` be split into smaller, more focused modules?**
  _Cohesion score 0.05919661733615222 - nodes in this community are weakly interconnected._
- **Should `ChatbotDbContext` be split into smaller, more focused modules?**
  _Cohesion score 0.05179704016913319 - nodes in this community are weakly interconnected._