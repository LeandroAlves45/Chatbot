# Graph Report - .  (2026-07-18)

## Corpus Check
- cluster-only mode — file stats not available

## Summary
- 814 nodes · 1491 edges · 36 communities (34 shown, 2 thin omitted)
- Extraction: 95% EXTRACTED · 5% INFERRED · 0% AMBIGUOUS · INFERRED: 73 edges (avg confidence: 0.77)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `b40ae671`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- .ExecuteAsync
- dependencies
- compilerOptions
- Domain.Interfaces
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
- DeleteConversationUseCaseTests
- IConversationRepository
- .ToSseStreamAsync
- .ExecuteAsync
- .ExecuteAsync
- Conversation
- LocalImageStorageServiceTests
- http
- ICacheService
- .ExecuteAsync
- RedisCacheService
- ValidationFilter
- .ExecuteAsync_WhenSaveFails_ShouldNotInvalidateCache
- HealthEndpointTests.cs
- CacheKeys
- ErrorHandlingMiddleware
- tsconfig.json
- .SetAsync
- vite-env.d.ts
- vite.config.ts

## God Nodes (most connected - your core abstractions)
1. `Conversation` - 24 edges
2. `Domain.Interfaces` - 22 edges
3. `compilerOptions` - 21 edges
4. `Domain.Entities` - 20 edges
5. `SendMessageUseCaseTests` - 19 edges
6. `Application.Common` - 18 edges
7. `cn()` - 18 edges
8. `Application.Abstractions` - 17 edges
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

## Communities (36 total, 2 thin omitted)

### Community 0 - ".ExecuteAsync"
Cohesion: 0.31
Nodes (7): GetConversationsUseCase, CancellationToken, IReadOnlyList, Task, Fact, Task, GetConversationsUseCaseTests

### Community 1 - "dependencies"
Cohesion: 0.05
Nodes (41): @base-ui/react, class-variance-authority, clsx, @fontsource-variable/geist, dependencies, @base-ui/react, class-variance-authority, clsx (+33 more)

### Community 2 - "compilerOptions"
Cohesion: 0.05
Nodes (40): compilerOptions, allowArbitraryExtensions, allowImportingTsExtensions, composite, erasableSyntaxOnly, jsx, lib, module (+32 more)

### Community 3 - "Domain.Interfaces"
Cohesion: 0.10
Nodes (26): AbstractValidator, CreateConversationRequest, RenameConversationRequest, SendMessageRequest, StreamPreparation, CreateConversationRequestValidator, RenameConversationRequestValidator, SendMessageRequestValidator (+18 more)

### Community 4 - "devDependencies"
Cohesion: 0.05
Nodes (39): eslint, eslint-config-prettier, @eslint/js, eslint-plugin-react-hooks, eslint-plugin-react-refresh, devDependencies, eslint, eslint-config-prettier (+31 more)

### Community 5 - "SendMessageUseCaseTests"
Cohesion: 0.17
Nodes (17): ChunkOrError, SendMessageUseCase, CancellationToken, Guid, IAsyncEnumerable, IReadOnlyList, StreamPreparation, Task (+9 more)

### Community 6 - "RenameConversationUseCaseTest"
Cohesion: 0.49
Nodes (4): Fact, Mock, Task, RenameConversationUseCaseTest

### Community 7 - "Tests.csproj"
Cohesion: 0.07
Nodes (30): net10.0, Microsoft.NET.Sdk, net10.0, Microsoft.NET.Sdk, net10.0, Microsoft.EntityFrameworkCore.Design (10.0.0), Microsoft.NET.Sdk, net10.0 (+22 more)

### Community 8 - "LocalImageStorageService"
Cohesion: 0.10
Nodes (17): string, ImageAttachmentRules, CancellationToken, Guid, ILogger, Stream, Task, LocalImageStorageService (+9 more)

### Community 9 - "api.ts"
Cohesion: 0.07
Nodes (43): MessageBubble(), MessageBubbleProps, ConversationListItem(), ConversationListItemProps, formatMessageTime(), formatRelativeTime(), formatAssistantContent(), api (+35 more)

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
Cohesion: 0.07
Nodes (30): App(), ChatHeader(), ChatInput(), ChatInputProps, EmptyState(), ErrorBanner(), ErrorBannerProps, MessageList() (+22 more)

### Community 14 - "DeleteConversationUseCaseTests"
Cohesion: 0.20
Nodes (10): DeleteConversationUseCase, CancellationToken, Guid, Stream, Task, IImageStorageService, Fact, Mock (+2 more)

### Community 15 - "IConversationRepository"
Cohesion: 0.21
Nodes (8): CreateConversationUseCase, CancellationToken, Task, RenameConversationUseCase, IConversationRepository, CancellationToken, Task, IUnitOfWork

### Community 16 - ".ToSseStreamAsync"
Cohesion: 0.14
Nodes (12): StreamEvent, StreamEventKind, ConversationResponse, MessageResponse, SendMessageResponse, CancellationToken, IAsyncEnumerable, ConversationEndpoints (+4 more)

### Community 17 - ".ExecuteAsync"
Cohesion: 0.26
Nodes (7): CancellationToken, Guid, Task, CancellationToken, Guid, IReadOnlyList, Task

### Community 18 - ".ExecuteAsync"
Cohesion: 0.27
Nodes (9): Guid, GetMessagesUseCase, CancellationToken, Guid, IReadOnlyList, Task, Fact, Task (+1 more)

### Community 19 - "Conversation"
Cohesion: 0.05
Nodes (38): AnthropicClient, DateTime, Guid, ICollection, Conversation, DateTime, Guid, Message (+30 more)

### Community 20 - "LocalImageStorageServiceTests"
Cohesion: 0.44
Nodes (4): Fact, Task, LocalImageStorageServiceTests, Tests.Integration.ExternalServices

### Community 21 - "http"
Cohesion: 0.20
Nodes (9): ASPNETCORE_ENVIRONMENT, applicationUrl, commandName, dotnetRunMessages, environmentVariables, launchBrowser, profiles, http (+1 more)

### Community 22 - "ICacheService"
Cohesion: 0.39
Nodes (4): ICacheService, CancellationToken, Task, TimeSpan

### Community 23 - ".ExecuteAsync"
Cohesion: 0.25
Nodes (4): Result, CancellationToken, Guid, Task

### Community 24 - "RedisCacheService"
Cohesion: 0.07
Nodes (27): CancellationToken, IConnectionMultiplexer, ILogger, Task, TimeSpan, RedisCacheService, Fact, IConnectionMultiplexer (+19 more)

### Community 25 - "ValidationFilter"
Cohesion: 0.29
Nodes (6): ValidationFilter, EndpointFilterDelegate, EndpointFilterInvocationContext, IEndpointFilter, IValidator, ValueTask

### Community 26 - ".ExecuteAsync_WhenSaveFails_ShouldNotInvalidateCache"
Cohesion: 0.60
Nodes (3): Fact, Task, CreateConversationUseCaseTests

### Community 27 - "HealthEndpointTests.cs"
Cohesion: 0.09
Nodes (21): Fact, InlineData, Task, Theory, HealthEndpointTests, HealthResponseBody, HealthWebApplicationFactory, CancellationToken (+13 more)

### Community 28 - "CacheKeys"
Cohesion: 0.50
Nodes (3): CacheKeys, string, TimeSpan

### Community 29 - "ErrorHandlingMiddleware"
Cohesion: 0.25
Nodes (6): ILogger, Task, ErrorHandlingMiddleware, WebApi.Middleware, HttpContext, RequestDelegate

### Community 31 - "tsconfig.json"
Cohesion: 0.29
Nodes (6): compilerOptions, paths, files, ./src/*, @/*, references

### Community 34 - ".SetAsync"
Cohesion: 0.28
Nodes (7): CancellationToken, Task, TimeSpan, NoOpCacheService, Fact, Task, NoOpCacheServiceTests

## Knowledge Gaps
- **169 isolated node(s):** `net10.0`, `FluentValidation.DependencyInjectionExtensions (12.1.1)`, `Microsoft.NET.Sdk`, `StreamPreparation`, `net10.0` (+164 more)
  These have ≤1 connection - possible missing edges or undocumented components.
- **2 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `Conversation` connect `Conversation` to `SendMessageUseCaseTests`, `RenameConversationUseCaseTest`, `DeleteConversationUseCaseTests`, `IConversationRepository`, `.ExecuteAsync`?**
  _High betweenness centrality (0.047) - this node is a cross-community bridge._
- **Why does `ICacheService` connect `ICacheService` to `.ExecuteAsync`, `.SetAsync`, `SendMessageUseCaseTests`, `DeleteConversationUseCaseTests`, `IConversationRepository`, `.ExecuteAsync`, `RedisCacheService`?**
  _High betweenness centrality (0.047) - this node is a cross-community bridge._
- **Why does `Infrastructure.Database` connect `Domain.Interfaces` to `HealthEndpointTests.cs`, `Infrastructure.Database.Migrations`, `Conversation`?**
  _High betweenness centrality (0.039) - this node is a cross-community bridge._
- **What connects `net10.0`, `FluentValidation.DependencyInjectionExtensions (12.1.1)`, `Microsoft.NET.Sdk` to the rest of the system?**
  _170 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `dependencies` be split into smaller, more focused modules?**
  _Cohesion score 0.047619047619047616 - nodes in this community are weakly interconnected._
- **Should `compilerOptions` be split into smaller, more focused modules?**
  _Cohesion score 0.05 - nodes in this community are weakly interconnected._
- **Should `Domain.Interfaces` be split into smaller, more focused modules?**
  _Cohesion score 0.09796806966618288 - nodes in this community are weakly interconnected._