# Graph Report - .  (2026-07-20)

## Corpus Check
- cluster-only mode — file stats not available

## Summary
- 1058 nodes · 2056 edges · 46 communities (44 shown, 2 thin omitted)
- Extraction: 95% EXTRACTED · 5% INFERRED · 0% AMBIGUOUS · INFERRED: 95 edges (avg confidence: 0.78)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `9d82f39c`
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
- IImageStorageService
- IConversationRepository
- Fact
- .ExecuteAsync
- .ExecuteAsync
- Conversation
- LocalImageStorageServiceTests
- http
- auth-store.ts
- AuthenticationTests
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
- MessageBubble.tsx
- vite-env.d.ts
- DeleteConversationUseCaseTests
- vite.config.ts
- chat-stores.test.ts
- TestAuthenticationHandler
- CacheKeys

## God Nodes (most connected - your core abstractions)
1. `ConversationEndpointsTests` - 30 edges
2. `Conversation` - 27 edges
3. `Domain.Entities` - 24 edges
4. `Domain.Interfaces` - 23 edges
5. `compilerOptions` - 21 edges
6. `Application.Common` - 19 edges
7. `Application.DTOs` - 19 edges
8. `ChatbotDbContext` - 19 edges
9. `SendMessageUseCaseTests` - 19 edges
10. `useChatStore` - 19 edges

## Surprising Connections (you probably didn't know these)
- `SendMessageUseCase` --references--> `ICacheService`  [EXTRACTED]
  backend/Application/UseCases/SendMessageUseCase.cs → backend/Application/Abstractions/ICacheService.cs
- `NoOpCacheService` --implements--> `ICacheService`  [EXTRACTED]
  backend/Infrastructure/Caching/NoOpCacheService.cs → backend/Application/Abstractions/ICacheService.cs
- `RedisCacheService` --implements--> `ICacheService`  [EXTRACTED]
  backend/Infrastructure/Caching/RedisCacheService.cs → backend/Application/Abstractions/ICacheService.cs
- `ConversationEndpointsFactory` --references--> `ICacheService`  [EXTRACTED]
  backend/Tests/Integration/WebApi/ConversationEndpointsTests.cs → backend/Application/Abstractions/ICacheService.cs
- `DeleteConversationUseCase` --references--> `IImageStorageService`  [EXTRACTED]
  backend/Application/UseCases/DeleteConversationUseCase.cs → backend/Domain/Interfaces/IImageStorageService.cs

## Import Cycles
- None detected.

## Communities (46 total, 2 thin omitted)

### Community 0 - ".ExecuteAsync"
Cohesion: 0.35
Nodes (6): CancellationToken, IReadOnlyList, Task, Fact, Task, GetConversationsUseCaseTests

### Community 1 - "dependencies"
Cohesion: 0.04
Nodes (44): @base-ui/react, class-variance-authority, clsx, @fontsource-variable/geist, dependencies, @base-ui/react, class-variance-authority, clsx (+36 more)

### Community 2 - "compilerOptions"
Cohesion: 0.05
Nodes (40): compilerOptions, allowArbitraryExtensions, allowImportingTsExtensions, composite, erasableSyntaxOnly, jsx, lib, module (+32 more)

### Community 3 - "Domain.Entities"
Cohesion: 0.07
Nodes (31): StreamPreparation, Guid, string, DefaultUser, SampleDto, ParsedSseEvent, string, WebApiIntegrationCollection (+23 more)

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
Cohesion: 0.06
Nodes (32): net10.0, Microsoft.NET.Sdk, net10.0, Microsoft.NET.Sdk, net10.0, Microsoft.EntityFrameworkCore.Design (10.0.0), Microsoft.NET.Sdk, net10.0 (+24 more)

### Community 8 - "LocalImageStorageService"
Cohesion: 0.10
Nodes (17): string, ImageAttachmentRules, CancellationToken, Guid, ILogger, Stream, Task, LocalImageStorageService (+9 more)

### Community 9 - "api.ts"
Cohesion: 0.13
Nodes (23): createAuthenticatedHeaders(), createConversation(), deleteConversation(), ensureSuccessfulResponse(), getConversations(), getMessages(), HTTP_ERROR_MESSAGES, parseSseBlock() (+15 more)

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
Nodes (12): AuthenticatedChat(), ChatHeader(), ChatInput(), ChatInputProps, EmptyState(), ErrorBanner(), ErrorBannerProps, MessageList() (+4 more)

### Community 14 - "IImageStorageService"
Cohesion: 0.36
Nodes (5): CancellationToken, Guid, Stream, Task, IImageStorageService

### Community 15 - "IConversationRepository"
Cohesion: 0.13
Nodes (16): ICacheService, CancellationToken, Task, TimeSpan, CreateConversationUseCase, DeleteConversationUseCase, GetConversationsUseCase, GetMessagesUseCase (+8 more)

### Community 16 - "Fact"
Cohesion: 0.06
Nodes (28): AbstractValidator, StreamEvent, StreamEventKind, CreateConversationRequest, MessageResponse, RenameConversationRequest, SendMessageRequest, SendMessageResponse (+20 more)

### Community 17 - ".ExecuteAsync"
Cohesion: 0.22
Nodes (8): CancellationToken, Guid, Task, CancellationToken, Guid, IReadOnlyList, Task, WebApplication

### Community 18 - ".ExecuteAsync"
Cohesion: 0.30
Nodes (8): Guid, CancellationToken, Guid, IReadOnlyList, Task, Fact, Task, GetMessagesUseCaseTests

### Community 19 - "Conversation"
Cohesion: 0.08
Nodes (32): DateTime, Guid, ICollection, Conversation, DateTime, Guid, ICollection, User (+24 more)

### Community 20 - "LocalImageStorageServiceTests"
Cohesion: 0.58
Nodes (3): Fact, Task, LocalImageStorageServiceTests

### Community 21 - "http"
Cohesion: 0.20
Nodes (9): ASPNETCORE_ENVIRONMENT, applicationUrl, commandName, dotnetRunMessages, environmentVariables, launchBrowser, profiles, http (+1 more)

### Community 22 - "auth-store.ts"
Cohesion: 0.16
Nodes (10): App(), AuthenticatedChat, LoginPage(), supabase, supabasePublishableKey, supabaseUrl, AuthState, useAuthStore (+2 more)

### Community 23 - "AuthenticationTests"
Cohesion: 0.44
Nodes (4): Fact, Task, WebApplicationFactoryClientOptions, AuthenticationTests

### Community 24 - "RedisCacheService"
Cohesion: 0.09
Nodes (23): CancellationToken, IConnectionMultiplexer, ILogger, Task, TimeSpan, RedisCacheService, Fact, IConnectionMultiplexer (+15 more)

### Community 25 - "ValidationFilterTests"
Cohesion: 0.17
Nodes (14): Fact, HttpContext, IServiceProvider, Task, ValidationFilterTests, ValidationFilter, DefaultEndpointFilterInvocationContext, EndpointFilterDelegate (+6 more)

### Community 26 - ".ExecuteAsync"
Cohesion: 0.18
Nodes (7): Result, ConversationResponse, CancellationToken, Task, Fact, Task, CreateConversationUseCaseTests

### Community 27 - ".GetHealthStatusAsync"
Cohesion: 0.09
Nodes (23): Fact, InlineData, Task, Theory, WebApplicationFactoryClientOptions, HealthEndpointTests, HealthResponseBody, Fact (+15 more)

### Community 28 - "Message"
Cohesion: 0.08
Nodes (29): AnthropicClient, DateTime, Guid, Message, CancellationToken, IAsyncEnumerable, IReadOnlyList, IAnthropicService (+21 more)

### Community 29 - "ErrorHandlingMiddleware"
Cohesion: 0.25
Nodes (6): HttpContext, ILogger, Task, ErrorHandlingMiddleware, WebApi.Middleware, RequestDelegate

### Community 30 - "ConversationEndpointsTests"
Cohesion: 0.11
Nodes (20): CancellationToken, DateTime, Fact, Guid, HttpResponseMessage, IAsyncEnumerable, IWebHostBuilder, List (+12 more)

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

### Community 37 - "MessageBubble.tsx"
Cohesion: 0.16
Nodes (16): MessageBubble(), MessageBubbleProps, ConversationListItem(), ConversationListItemProps, formatMessageTime(), formatRelativeTime(), formatAssistantContent(), StreamErrorPayload (+8 more)

### Community 39 - "DeleteConversationUseCaseTests"
Cohesion: 0.49
Nodes (4): Fact, Mock, Task, DeleteConversationUseCaseTests

### Community 41 - "chat-stores.test.ts"
Cohesion: 0.27
Nodes (7): api, StreamInterruptedError, buildMessage(), buildSendMessageResponse(), createControlledStream(), Deferred, deferredPromise()

### Community 42 - "TestAuthenticationHandler"
Cohesion: 0.25
Nodes (7): AuthenticateResult, AuthenticationHandler, AuthenticationSchemeOptions, string, Task, TestAuthenticationHandler, TestAuthenticationOptions

### Community 45 - "CacheKeys"
Cohesion: 0.50
Nodes (3): CacheKeys, string, TimeSpan

## Knowledge Gaps
- **196 isolated node(s):** `net10.0`, `FluentValidation.DependencyInjectionExtensions (12.1.1)`, `Microsoft.NET.Sdk`, `StreamPreparation`, `net10.0` (+191 more)
  These have ≤1 connection - possible missing edges or undocumented components.
- **2 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `Conversation` connect `Conversation` to `ConversationTests`, `SendMessageUseCaseTests`, `RenameConversationUseCaseTest`, `DeleteConversationUseCaseTests`, `.ExecuteAsync`, `.ExecuteAsync`, `Message`, `ConversationEndpointsTests`?**
  _High betweenness centrality (0.064) - this node is a cross-community bridge._
- **Why does `Application.DTOs` connect `Domain.Entities` to `Fact`?**
  _High betweenness centrality (0.048) - this node is a cross-community bridge._
- **Why does `Domain.Entities` connect `Domain.Entities` to `LocalImageStorageService`, `Conversation`, `Message`?**
  _High betweenness centrality (0.046) - this node is a cross-community bridge._
- **What connects `net10.0`, `FluentValidation.DependencyInjectionExtensions (12.1.1)`, `Microsoft.NET.Sdk` to the rest of the system?**
  _197 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `dependencies` be split into smaller, more focused modules?**
  _Cohesion score 0.044444444444444446 - nodes in this community are weakly interconnected._
- **Should `compilerOptions` be split into smaller, more focused modules?**
  _Cohesion score 0.05 - nodes in this community are weakly interconnected._
- **Should `Domain.Entities` be split into smaller, more focused modules?**
  _Cohesion score 0.07039337474120083 - nodes in this community are weakly interconnected._