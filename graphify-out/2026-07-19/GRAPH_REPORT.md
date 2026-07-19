# Graph Report - .  (2026-07-19)

## Corpus Check
- cluster-only mode — file stats not available

## Summary
- 1003 nodes · 1947 edges · 45 communities (42 shown, 3 thin omitted)
- Extraction: 95% EXTRACTED · 5% INFERRED · 0% AMBIGUOUS · INFERRED: 95 edges (avg confidence: 0.78)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `902a1b39`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- .ExecuteAsync
- dependencies
- compilerOptions
- Domain.Entities
- devDependencies
- SendMessageUseCaseTests
- RenameConversationUseCaseTest
- Tests.csproj
- LocalImageStorageService
- api.ts
- Infrastructure.Database.Migrations
- components.json
- compilerOptions
- chat-store.ts
- .ExecuteAsync
- .ExecuteAsync
- Fact
- IConversationRepository
- .ExecuteAsync
- Conversation
- LocalImageStorageServiceTests
- http
- ICacheService
- Result
- RedisCacheService
- ValidationFilterTests
- .ExecuteAsync
- .GetHealthStatusAsync
- Message
- ErrorHandlingMiddleware
- ConversationEndpointsTests
- tsconfig.json
- ConversationTests
- Sidebar.tsx
- .SetAsync
- cn
- Chatbot
- ConversationListItem.tsx
- vite-env.d.ts
- MessageBubble.tsx
- vite.config.ts
- chat-stores.test.ts
- ConversationEndpointsFactory

## God Nodes (most connected - your core abstractions)
1. `ConversationEndpointsTests` - 30 edges
2. `Conversation` - 27 edges
3. `Domain.Entities` - 24 edges
4. `Domain.Interfaces` - 23 edges
5. `compilerOptions` - 21 edges
6. `Application.Common` - 19 edges
7. `ChatbotDbContext` - 19 edges
8. `SendMessageUseCaseTests` - 19 edges
9. `Application.Abstractions` - 18 edges
10. `Application.DTOs` - 18 edges

## Surprising Connections (you probably didn't know these)
- `CreateConversationUseCase` --references--> `ICacheService`  [EXTRACTED]
  backend/Application/UseCases/CreateConversationUseCase.cs → backend/Application/Abstractions/ICacheService.cs
- `DeleteConversationUseCase` --references--> `ICacheService`  [EXTRACTED]
  backend/Application/UseCases/DeleteConversationUseCase.cs → backend/Application/Abstractions/ICacheService.cs
- `GetConversationsUseCase` --references--> `ICacheService`  [EXTRACTED]
  backend/Application/UseCases/GetConversationsUseCase.cs → backend/Application/Abstractions/ICacheService.cs
- `GetMessagesUseCase` --references--> `ICacheService`  [EXTRACTED]
  backend/Application/UseCases/GetMessagesUseCase.cs → backend/Application/Abstractions/ICacheService.cs
- `RenameConversationUseCase` --references--> `ICacheService`  [EXTRACTED]
  backend/Application/UseCases/RenameConversationUseCase.cs → backend/Application/Abstractions/ICacheService.cs

## Import Cycles
- None detected.

## Communities (45 total, 3 thin omitted)

### Community 0 - ".ExecuteAsync"
Cohesion: 0.35
Nodes (6): CancellationToken, IReadOnlyList, Task, Fact, Task, GetConversationsUseCaseTests

### Community 1 - "dependencies"
Cohesion: 0.05
Nodes (42): @base-ui/react, class-variance-authority, clsx, @fontsource-variable/geist, dependencies, @base-ui/react, class-variance-authority, clsx (+34 more)

### Community 2 - "compilerOptions"
Cohesion: 0.05
Nodes (40): compilerOptions, allowArbitraryExtensions, allowImportingTsExtensions, composite, erasableSyntaxOnly, jsx, lib, module (+32 more)

### Community 3 - "Domain.Entities"
Cohesion: 0.08
Nodes (26): StreamPreparation, Guid, string, DefaultUser, SampleDto, ParsedSseEvent, HttpObservation, Infrastructure.Repositories (+18 more)

### Community 4 - "devDependencies"
Cohesion: 0.05
Nodes (41): eslint, eslint-config-prettier, @eslint/js, eslint-plugin-react-hooks, eslint-plugin-react-refresh, devDependencies, eslint, eslint-config-prettier (+33 more)

### Community 5 - "SendMessageUseCaseTests"
Cohesion: 0.17
Nodes (17): ChunkOrError, SendMessageUseCase, CancellationToken, Guid, IAsyncEnumerable, IReadOnlyList, StreamPreparation, Task (+9 more)

### Community 6 - "RenameConversationUseCaseTest"
Cohesion: 0.49
Nodes (4): Fact, Mock, Task, RenameConversationUseCaseTest

### Community 7 - "Tests.csproj"
Cohesion: 0.07
Nodes (31): net10.0, Microsoft.NET.Sdk, net10.0, Microsoft.NET.Sdk, net10.0, Microsoft.EntityFrameworkCore.Design (10.0.0), Microsoft.NET.Sdk, net10.0 (+23 more)

### Community 8 - "LocalImageStorageService"
Cohesion: 0.11
Nodes (16): string, ImageAttachmentRules, CancellationToken, Guid, ILogger, Stream, Task, LocalImageStorageService (+8 more)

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

### Community 13 - "chat-store.ts"
Cohesion: 0.15
Nodes (12): App(), ChatHeader(), ChatInput(), ChatInputProps, EmptyState(), ErrorBanner(), ErrorBannerProps, MessageList() (+4 more)

### Community 14 - ".ExecuteAsync"
Cohesion: 0.21
Nodes (9): DeleteConversationUseCase, CancellationToken, Guid, Task, CancellationToken, Guid, Stream, Task (+1 more)

### Community 15 - ".ExecuteAsync"
Cohesion: 0.20
Nodes (8): CreateConversationUseCase, RenameConversationUseCase, CancellationToken, Guid, Task, CancellationToken, Task, IUnitOfWork

### Community 16 - "Fact"
Cohesion: 0.05
Nodes (30): AbstractValidator, StreamEvent, StreamEventKind, ConversationResponse, CreateConversationRequest, MessageResponse, RenameConversationRequest, SendMessageRequest (+22 more)

### Community 17 - "IConversationRepository"
Cohesion: 0.33
Nodes (7): GetConversationsUseCase, GetMessagesUseCase, CancellationToken, Guid, IReadOnlyList, Task, IConversationRepository

### Community 18 - ".ExecuteAsync"
Cohesion: 0.14
Nodes (15): CacheKeys, Guid, string, TimeSpan, CancellationToken, Guid, IReadOnlyList, Task (+7 more)

### Community 19 - "Conversation"
Cohesion: 0.08
Nodes (32): DateTime, Guid, ICollection, Conversation, DateTime, Guid, ICollection, User (+24 more)

### Community 20 - "LocalImageStorageServiceTests"
Cohesion: 0.44
Nodes (4): Fact, Task, LocalImageStorageServiceTests, Tests.Integration.ExternalServices

### Community 21 - "http"
Cohesion: 0.20
Nodes (9): ASPNETCORE_ENVIRONMENT, applicationUrl, commandName, dotnetRunMessages, environmentVariables, launchBrowser, profiles, http (+1 more)

### Community 22 - "ICacheService"
Cohesion: 0.39
Nodes (4): ICacheService, CancellationToken, Task, TimeSpan

### Community 24 - "RedisCacheService"
Cohesion: 0.09
Nodes (23): CancellationToken, IConnectionMultiplexer, ILogger, Task, TimeSpan, RedisCacheService, Fact, IConnectionMultiplexer (+15 more)

### Community 25 - "ValidationFilterTests"
Cohesion: 0.17
Nodes (14): Fact, HttpContext, IServiceProvider, Task, ValidationFilterTests, ValidationFilter, DefaultEndpointFilterInvocationContext, EndpointFilterDelegate (+6 more)

### Community 26 - ".ExecuteAsync"
Cohesion: 0.31
Nodes (5): CancellationToken, Task, Fact, Task, CreateConversationUseCaseTests

### Community 27 - ".GetHealthStatusAsync"
Cohesion: 0.09
Nodes (23): Fact, InlineData, Task, Theory, HealthEndpointTests, HealthResponseBody, string, WebApiIntegrationCollection (+15 more)

### Community 28 - "Message"
Cohesion: 0.07
Nodes (30): AnthropicClient, DateTime, Guid, Message, CancellationToken, IAsyncEnumerable, IReadOnlyList, IAnthropicService (+22 more)

### Community 29 - "ErrorHandlingMiddleware"
Cohesion: 0.25
Nodes (6): HttpContext, ILogger, Task, ErrorHandlingMiddleware, WebApi.Middleware, RequestDelegate

### Community 30 - "ConversationEndpointsTests"
Cohesion: 0.16
Nodes (12): CancellationToken, DateTime, Fact, Guid, HttpResponseMessage, IAsyncEnumerable, List, Task (+4 more)

### Community 31 - "tsconfig.json"
Cohesion: 0.29
Nodes (6): compilerOptions, paths, files, ./src/*, @/*, references

### Community 32 - "ConversationTests"
Cohesion: 0.17
Nodes (8): Fact, Task, ConversationPersistencePostgresTests, DateTime, Fact, ConversationTests, PostgreSqlContainer, Trait

### Community 33 - "Sidebar.tsx"
Cohesion: 0.19
Nodes (8): DeleteConversationDialog(), DeleteConversationDialogProps, Sidebar(), SidebarProps, Button(), buttonVariants, ApiError, initialChatState

### Community 34 - ".SetAsync"
Cohesion: 0.28
Nodes (7): CancellationToken, Task, TimeSpan, NoOpCacheService, Fact, Task, NoOpCacheServiceTests

### Community 35 - "cn"
Cohesion: 0.23
Nodes (11): Avatar(), AvatarBadge(), AvatarFallback(), AvatarGroup(), AvatarGroupCount(), AvatarImage(), ScrollArea(), ScrollBar() (+3 more)

### Community 36 - "Chatbot"
Cohesion: 0.12
Nodes (14): Proprietary License, 1. Start infrastructure, 2. Backend, 3. Frontend, Architecture, Chatbot, Getting Started, License (+6 more)

### Community 37 - "ConversationListItem.tsx"
Cohesion: 0.27
Nodes (8): ConversationListItem(), ConversationListItemProps, formatRelativeTime(), ChatState, buildConversation(), renderItem(), RenderOptions, ConversationResponse

### Community 39 - "MessageBubble.tsx"
Cohesion: 0.33
Nodes (8): MessageBubble(), MessageBubbleProps, formatMessageTime(), formatAssistantContent(), StreamErrorPayload, buildMessage(), renderMessageBubble(), MessageResponse

### Community 41 - "chat-stores.test.ts"
Cohesion: 0.27
Nodes (7): api, StreamInterruptedError, buildMessage(), buildSendMessageResponse(), createControlledStream(), Deferred, deferredPromise()

### Community 42 - "ConversationEndpointsFactory"
Cohesion: 0.25
Nodes (7): IWebHostBuilder, Mock, ConversationEndpointsFactory, IWebHostBuilder, HealthWebApplicationFactory, Program, WebApplicationFactory

## Knowledge Gaps
- **187 isolated node(s):** `net10.0`, `FluentValidation.DependencyInjectionExtensions (12.1.1)`, `Microsoft.NET.Sdk`, `StreamPreparation`, `net10.0` (+182 more)
  These have ≤1 connection - possible missing edges or undocumented components.
- **3 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `Conversation` connect `Conversation` to `ConversationTests`, `SendMessageUseCaseTests`, `RenameConversationUseCaseTest`, `IConversationRepository`, `.ExecuteAsync`, `.ExecuteAsync`, `Message`, `ConversationEndpointsTests`?**
  _High betweenness centrality (0.063) - this node is a cross-community bridge._
- **Why does `ChatbotDbContext` connect `Conversation` to `ConversationTests`, `.GetHealthStatusAsync`, `Domain.Entities`, `Message`?**
  _High betweenness centrality (0.052) - this node is a cross-community bridge._
- **Why does `Infrastructure.Database` connect `Domain.Entities` to `Infrastructure.Database.Migrations`, `Conversation`?**
  _High betweenness centrality (0.047) - this node is a cross-community bridge._
- **What connects `net10.0`, `FluentValidation.DependencyInjectionExtensions (12.1.1)`, `Microsoft.NET.Sdk` to the rest of the system?**
  _188 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `dependencies` be split into smaller, more focused modules?**
  _Cohesion score 0.046511627906976744 - nodes in this community are weakly interconnected._
- **Should `compilerOptions` be split into smaller, more focused modules?**
  _Cohesion score 0.05 - nodes in this community are weakly interconnected._
- **Should `Domain.Entities` be split into smaller, more focused modules?**
  _Cohesion score 0.08397337429595494 - nodes in this community are weakly interconnected._