# Graph Report - Chatbot  (2026-07-14)

## Corpus Check
- 82 files · ~94,760 words
- Verdict: corpus is large enough that graph structure adds value.

## Summary
- 576 nodes · 894 edges · 24 communities (22 shown, 2 thin omitted)
- Extraction: 97% EXTRACTED · 3% INFERRED · 0% AMBIGUOUS · INFERRED: 30 edges (avg confidence: 0.76)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `af0c02ad`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- Domain.Entities
- cn
- .ExecuteAsync
- compilerOptions
- dependencies
- devDependencies
- chat-store.ts
- Infrastructure.csproj
- Conversation
- Infrastructure.Database
- Message
- components.json
- compilerOptions
- .ExecuteAsync
- http
- ErrorHandlingMiddleware
- ValidationFilter
- tsconfig.json
- DefaultUser
- vite-env.d.ts
- vite.config.ts
- .AddMessage

## God Nodes (most connected - your core abstractions)
1. `compilerOptions` - 21 edges
2. `Domain.Entities` - 20 edges
3. `cn()` - 18 edges
4. `Domain.Interfaces` - 17 edges
5. `Conversation` - 16 edges
6. `compilerOptions` - 16 edges
7. `SendMessageUseCaseTests` - 14 edges
8. `ChatbotDbContext` - 13 edges
9. `Application.DTOs` - 12 edges
10. `Message` - 12 edges

## Surprising Connections (you probably didn't know these)
- `CreateConversationUseCase` --references--> `IConversationRepository`  [EXTRACTED]
  backend/Application/UseCases/CreateConversationUseCase.cs → backend/Domain/Interfaces/IConversationRepository.cs
- `GetMessagesUseCase` --references--> `IConversationRepository`  [EXTRACTED]
  backend/Application/UseCases/GetMessagesUseCase.cs → backend/Domain/Interfaces/IConversationRepository.cs
- `SendMessageUseCase` --references--> `IAnthropicService`  [EXTRACTED]
  backend/Application/UseCases/SendMessageUseCase.cs → backend/Domain/Interfaces/IAnthropicService.cs
- `SendMessageUseCase` --references--> `IConversationRepository`  [EXTRACTED]
  backend/Application/UseCases/SendMessageUseCase.cs → backend/Domain/Interfaces/IConversationRepository.cs
- `SendMessageUseCase` --references--> `IUnitOfWork`  [EXTRACTED]
  backend/Application/UseCases/SendMessageUseCase.cs → backend/Domain/Interfaces/IUnitOfWork.cs

## Import Cycles
- None detected.

## Communities (24 total, 2 thin omitted)

### Community 0 - "Domain.Entities"
Cohesion: 0.10
Nodes (21): CreateConversationUseCase, StreamPreparation, Guid, string, DefaultUser, IUnitOfWork, CancellationToken, Task (+13 more)

### Community 1 - "cn"
Cohesion: 0.09
Nodes (26): App(), ChatHeader(), ChatInput(), ChatInputProps, EmptyState(), ErrorBanner(), ErrorBannerProps, MessageList() (+18 more)

### Community 2 - ".ExecuteAsync"
Cohesion: 0.05
Nodes (34): AbstractValidator, Result, ConversationResponse, CreateConversationRequest, MessageResponse, SendMessageRequest, CancellationToken, Task (+26 more)

### Community 3 - "compilerOptions"
Cohesion: 0.05
Nodes (40): compilerOptions, allowArbitraryExtensions, allowImportingTsExtensions, composite, erasableSyntaxOnly, jsx, lib, module (+32 more)

### Community 4 - "dependencies"
Cohesion: 0.05
Nodes (39): @base-ui/react, class-variance-authority, clsx, @fontsource-variable/geist, dependencies, @base-ui/react, class-variance-authority, clsx (+31 more)

### Community 5 - "devDependencies"
Cohesion: 0.05
Nodes (39): eslint, eslint-config-prettier, @eslint/js, eslint-plugin-react-hooks, eslint-plugin-react-refresh, devDependencies, eslint, eslint-config-prettier (+31 more)

### Community 6 - "chat-store.ts"
Cohesion: 0.08
Nodes (36): MessageBubble(), MessageBubbleProps, ConversationListItem(), ConversationListItemProps, formatMessageTime(), formatRelativeTime(), formatAssistantContent(), api (+28 more)

### Community 7 - "Infrastructure.csproj"
Cohesion: 0.07
Nodes (29): net10.0, Microsoft.NET.Sdk, net10.0, Microsoft.NET.Sdk, net10.0, Microsoft.EntityFrameworkCore.Design (10.0.0), Microsoft.NET.Sdk, net10.0 (+21 more)

### Community 8 - "Conversation"
Cohesion: 0.10
Nodes (19): DateTime, Guid, ICollection, Conversation, DateTime, Guid, ICollection, User (+11 more)

### Community 9 - "Infrastructure.Database"
Cohesion: 0.09
Nodes (13): MigrationBuilder, ModelBuilder, InitialCreate, InitialCreate, MigrationBuilder, ModelBuilder, AddValueGeneratedNeverToIds, AddValueGeneratedNeverToIds (+5 more)

### Community 10 - "Message"
Cohesion: 0.07
Nodes (24): AnthropicClient, GetMessagesUseCase, DateTime, Guid, Message, CancellationToken, IAsyncEnumerable, IReadOnlyList (+16 more)

### Community 11 - "components.json"
Cohesion: 0.09
Nodes (21): aliases, components, hooks, lib, ui, utils, iconLibrary, menuAccent (+13 more)

### Community 12 - "compilerOptions"
Cohesion: 0.10
Nodes (20): compilerOptions, allowImportingTsExtensions, composite, erasableSyntaxOnly, lib, module, moduleDetection, noEmit (+12 more)

### Community 13 - ".ExecuteAsync"
Cohesion: 0.14
Nodes (19): ChunkOrError, SendMessageUseCase, CancellationToken, Guid, IAsyncEnumerable, IReadOnlyList, StreamPreparation, Task (+11 more)

### Community 14 - "http"
Cohesion: 0.20
Nodes (9): ASPNETCORE_ENVIRONMENT, applicationUrl, commandName, dotnetRunMessages, environmentVariables, launchBrowser, profiles, http (+1 more)

### Community 15 - "ErrorHandlingMiddleware"
Cohesion: 0.25
Nodes (6): Task, ErrorHandlingMiddleware, WebApi.Middleware, HttpContext, ILogger, RequestDelegate

### Community 16 - "ValidationFilter"
Cohesion: 0.29
Nodes (6): ValidationFilter, EndpointFilterDelegate, EndpointFilterInvocationContext, IEndpointFilter, IValidator, ValueTask

### Community 17 - "tsconfig.json"
Cohesion: 0.29
Nodes (6): compilerOptions, paths, files, ./src/*, @/*, references

### Community 18 - "DefaultUser"
Cohesion: 0.15
Nodes (10): StreamEvent, StreamEventKind, SendMessageResponse, CancellationToken, IAsyncEnumerable, ConversationEndpoints, EventName, Payload (+2 more)

### Community 23 - ".AddMessage"
Cohesion: 0.39
Nodes (3): Fact, ConversationTests, Tests.Unit.Domain

## Knowledge Gaps
- **161 isolated node(s):** `net10.0`, `FluentValidation.DependencyInjectionExtensions (12.1.1)`, `Microsoft.NET.Sdk`, `StreamPreparation`, `net10.0` (+156 more)
  These have ≤1 connection - possible missing edges or undocumented components.
- **2 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `Infrastructure.Database` connect `Domain.Entities` to `Conversation`, `Infrastructure.Database`?**
  _High betweenness centrality (0.037) - this node is a cross-community bridge._
- **Why does `Conversation` connect `Conversation` to `Message`, `.ExecuteAsync`, `.ExecuteAsync`, `.AddMessage`?**
  _High betweenness centrality (0.032) - this node is a cross-community bridge._
- **Why does `Message` connect `Message` to `Conversation`, `Domain.Entities`, `.ExecuteAsync`, `.AddMessage`?**
  _High betweenness centrality (0.030) - this node is a cross-community bridge._
- **What connects `net10.0`, `FluentValidation.DependencyInjectionExtensions (12.1.1)`, `Microsoft.NET.Sdk` to the rest of the system?**
  _162 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Domain.Entities` be split into smaller, more focused modules?**
  _Cohesion score 0.10299003322259136 - nodes in this community are weakly interconnected._
- **Should `cn` be split into smaller, more focused modules?**
  _Cohesion score 0.08687943262411348 - nodes in this community are weakly interconnected._
- **Should `.ExecuteAsync` be split into smaller, more focused modules?**
  _Cohesion score 0.05254901960784314 - nodes in this community are weakly interconnected._