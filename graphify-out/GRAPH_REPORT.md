# Graph Report - .  (2026-07-17)

## Corpus Check
- cluster-only mode — file stats not available

## Summary
- 739 nodes · 1305 edges · 40 communities (37 shown, 3 thin omitted)
- Extraction: 96% EXTRACTED · 4% INFERRED · 0% AMBIGUOUS · INFERRED: 52 edges (avg confidence: 0.76)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `816ac113`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- IConversationRepository
- dependencies
- compilerOptions
- Domain.Interfaces
- devDependencies
- SendMessageUseCaseTests
- ConversationTests
- Tests.csproj
- LocalImageStorageService
- api.ts
- Infrastructure.Database.Migrations
- components.json
- compilerOptions
- chat-store.ts
- .ExecuteAsync
- cn
- .ToSseStreamAsync
- chat-stores.test.ts
- .ExecuteAsync
- Conversation
- LocalImageStorageServiceTests
- http
- MessageBubble.tsx
- DeleteConversationUseCase
- RedisCacheService
- ValidationFilter
- Message
- HealthStatusService
- .ExecuteAsync
- ErrorHandlingMiddleware
- ConversationListItem.tsx
- tsconfig.json
- ICacheService
- .ExecuteAsync
- NoOpCacheService
- Sidebar.test.tsx
- vite-env.d.ts
- vite.config.ts

## God Nodes (most connected - your core abstractions)
1. `Conversation` - 24 edges
2. `Domain.Interfaces` - 22 edges
3. `compilerOptions` - 21 edges
4. `Domain.Entities` - 20 edges
5. `Application.Common` - 18 edges
6. `cn()` - 18 edges
7. `SendMessageUseCaseTests` - 17 edges
8. `Application.Abstractions` - 16 edges
9. `useChatStore` - 16 edges
10. `compilerOptions` - 16 edges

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

## Communities (40 total, 3 thin omitted)

### Community 0 - "IConversationRepository"
Cohesion: 0.15
Nodes (11): CreateConversationUseCase, CancellationToken, Task, RenameConversationUseCase, IConversationRepository, CancellationToken, Task, IUnitOfWork (+3 more)

### Community 1 - "dependencies"
Cohesion: 0.05
Nodes (41): @base-ui/react, class-variance-authority, clsx, @fontsource-variable/geist, dependencies, @base-ui/react, class-variance-authority, clsx (+33 more)

### Community 2 - "compilerOptions"
Cohesion: 0.05
Nodes (40): compilerOptions, allowArbitraryExtensions, allowImportingTsExtensions, composite, erasableSyntaxOnly, jsx, lib, module (+32 more)

### Community 3 - "Domain.Interfaces"
Cohesion: 0.13
Nodes (19): StreamPreparation, Guid, string, DefaultUser, Program, Infrastructure.Repositories, Application.Abstractions, WebApi.Filters (+11 more)

### Community 4 - "devDependencies"
Cohesion: 0.05
Nodes (39): eslint, eslint-config-prettier, @eslint/js, eslint-plugin-react-hooks, eslint-plugin-react-refresh, devDependencies, eslint, eslint-config-prettier (+31 more)

### Community 5 - "SendMessageUseCaseTests"
Cohesion: 0.13
Nodes (21): CacheKeys, Guid, string, TimeSpan, ChunkOrError, SendMessageUseCase, CancellationToken, Guid (+13 more)

### Community 6 - "ConversationTests"
Cohesion: 0.32
Nodes (3): DateTime, Fact, ConversationTests

### Community 7 - "Tests.csproj"
Cohesion: 0.07
Nodes (30): net10.0, Microsoft.NET.Sdk, net10.0, Microsoft.NET.Sdk, net10.0, Microsoft.EntityFrameworkCore.Design (10.0.0), Microsoft.NET.Sdk, net10.0 (+22 more)

### Community 8 - "LocalImageStorageService"
Cohesion: 0.10
Nodes (17): string, ImageAttachmentRules, CancellationToken, Guid, ILogger, Stream, Task, LocalImageStorageService (+9 more)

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
Cohesion: 0.13
Nodes (14): App(), ChatHeader(), ChatInput(), ChatInputProps, EmptyState(), ErrorBanner(), ErrorBannerProps, MessageList() (+6 more)

### Community 14 - ".ExecuteAsync"
Cohesion: 0.22
Nodes (8): CancellationToken, Guid, Task, CancellationToken, Guid, IReadOnlyList, Task, WebApplication

### Community 15 - "cn"
Cohesion: 0.16
Nodes (15): DeleteConversationDialog(), DeleteConversationDialogProps, Avatar(), AvatarBadge(), AvatarFallback(), AvatarGroup(), AvatarGroupCount(), AvatarImage() (+7 more)

### Community 16 - ".ToSseStreamAsync"
Cohesion: 0.09
Nodes (20): AbstractValidator, StreamEvent, StreamEventKind, ConversationResponse, CreateConversationRequest, MessageResponse, RenameConversationRequest, SendMessageRequest (+12 more)

### Community 17 - "chat-stores.test.ts"
Cohesion: 0.43
Nodes (5): buildMessage(), buildSendMessageResponse(), createControlledStream(), Deferred, deferredPromise()

### Community 18 - ".ExecuteAsync"
Cohesion: 0.24
Nodes (8): GetMessagesUseCase, CancellationToken, Guid, IReadOnlyList, Task, Fact, Task, GetMessagesUseCaseTests

### Community 19 - "Conversation"
Cohesion: 0.08
Nodes (26): DateTime, Guid, ICollection, Conversation, DateTime, Guid, ICollection, User (+18 more)

### Community 20 - "LocalImageStorageServiceTests"
Cohesion: 0.42
Nodes (4): Fact, Task, LocalImageStorageServiceTests, Tests.Integration.ExternalServices

### Community 21 - "http"
Cohesion: 0.20
Nodes (9): ASPNETCORE_ENVIRONMENT, applicationUrl, commandName, dotnetRunMessages, environmentVariables, launchBrowser, profiles, http (+1 more)

### Community 22 - "MessageBubble.tsx"
Cohesion: 0.26
Nodes (9): MessageBubble(), MessageBubbleProps, formatMessageTime(), formatAssistantContent(), StreamErrorPayload, ChatState, buildMessage(), renderMessageBubble() (+1 more)

### Community 23 - "DeleteConversationUseCase"
Cohesion: 0.19
Nodes (10): DeleteConversationUseCase, CancellationToken, Guid, Stream, Task, IImageStorageService, Fact, Mock (+2 more)

### Community 24 - "RedisCacheService"
Cohesion: 0.30
Nodes (8): CancellationToken, ILogger, Task, TimeSpan, RedisCacheService, IConnectionMultiplexer, IDatabase, RedisException

### Community 25 - "ValidationFilter"
Cohesion: 0.29
Nodes (6): ValidationFilter, EndpointFilterDelegate, EndpointFilterInvocationContext, IEndpointFilter, IValidator, ValueTask

### Community 26 - "Message"
Cohesion: 0.13
Nodes (13): AnthropicClient, DateTime, Guid, Message, CancellationToken, IAsyncEnumerable, IReadOnlyList, IAnthropicService (+5 more)

### Community 27 - "HealthStatusService"
Cohesion: 0.18
Nodes (10): CancellationToken, Task, HealthStatusService, CancellationToken, Task, ApplicationHealthStatus, CacheHealthStatus, IHealthStatusService (+2 more)

### Community 28 - ".ExecuteAsync"
Cohesion: 0.27
Nodes (7): GetConversationsUseCase, CancellationToken, IReadOnlyList, Task, Fact, Task, GetConversationsUseCaseTests

### Community 29 - "ErrorHandlingMiddleware"
Cohesion: 0.25
Nodes (6): ILogger, Task, ErrorHandlingMiddleware, WebApi.Middleware, HttpContext, RequestDelegate

### Community 30 - "ConversationListItem.tsx"
Cohesion: 0.36
Nodes (7): ConversationListItem(), ConversationListItemProps, formatRelativeTime(), buildConversation(), renderItem(), RenderOptions, ConversationResponse

### Community 31 - "tsconfig.json"
Cohesion: 0.29
Nodes (6): compilerOptions, paths, files, ./src/*, @/*, references

### Community 32 - "ICacheService"
Cohesion: 0.39
Nodes (4): ICacheService, CancellationToken, Task, TimeSpan

### Community 33 - ".ExecuteAsync"
Cohesion: 0.25
Nodes (4): Result, CancellationToken, Guid, Task

### Community 34 - "NoOpCacheService"
Cohesion: 0.50
Nodes (4): CancellationToken, Task, TimeSpan, NoOpCacheService

## Knowledge Gaps
- **167 isolated node(s):** `net10.0`, `FluentValidation.DependencyInjectionExtensions (12.1.1)`, `Microsoft.NET.Sdk`, `StreamPreparation`, `net10.0` (+162 more)
  These have ≤1 connection - possible missing edges or undocumented components.
- **3 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `Conversation` connect `Conversation` to `IConversationRepository`, `SendMessageUseCaseTests`, `ConversationTests`, `.ExecuteAsync`, `DeleteConversationUseCase`, `Message`?**
  _High betweenness centrality (0.050) - this node is a cross-community bridge._
- **Why does `Infrastructure.Database` connect `Domain.Interfaces` to `HealthStatusService`, `Infrastructure.Database.Migrations`, `Conversation`?**
  _High betweenness centrality (0.038) - this node is a cross-community bridge._
- **Why does `ChatbotDbContext` connect `Conversation` to `HealthStatusService`, `Message`, `Domain.Interfaces`?**
  _High betweenness centrality (0.033) - this node is a cross-community bridge._
- **What connects `net10.0`, `FluentValidation.DependencyInjectionExtensions (12.1.1)`, `Microsoft.NET.Sdk` to the rest of the system?**
  _168 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `dependencies` be split into smaller, more focused modules?**
  _Cohesion score 0.047619047619047616 - nodes in this community are weakly interconnected._
- **Should `compilerOptions` be split into smaller, more focused modules?**
  _Cohesion score 0.05 - nodes in this community are weakly interconnected._
- **Should `Domain.Interfaces` be split into smaller, more focused modules?**
  _Cohesion score 0.13002114164904863 - nodes in this community are weakly interconnected._