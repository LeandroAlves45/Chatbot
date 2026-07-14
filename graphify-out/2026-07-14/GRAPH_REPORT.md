# Graph Report - Chatbot  (2026-07-13)

## Corpus Check
- 80 files · ~92,098 words
- Verdict: corpus is large enough that graph structure adds value.

## Summary
- 524 nodes · 757 edges · 23 communities (21 shown, 2 thin omitted)
- Extraction: 97% EXTRACTED · 3% INFERRED · 0% AMBIGUOUS · INFERRED: 24 edges (avg confidence: 0.75)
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

## God Nodes (most connected - your core abstractions)
1. `compilerOptions` - 21 edges
2. `Domain.Entities` - 19 edges
3. `cn()` - 18 edges
4. `Domain.Interfaces` - 17 edges
5. `compilerOptions` - 16 edges
6. `Conversation` - 14 edges
7. `ChatbotDbContext` - 13 edges
8. `Application.DTOs` - 12 edges
9. `useChatStore` - 12 edges
10. `Message` - 11 edges

## Surprising Connections (you probably didn't know these)
- `ConversationListItemProps` --references--> `ConversationResponse`  [EXTRACTED]
  frontend/src/components/conversation/ConversationListItem.tsx → frontend/src/types/api.ts
- `Conversation` --references--> `Message`  [EXTRACTED]
  backend/Domain/Entities/Conversation.cs → backend/Domain/Entities/Message.cs
- `ChatbotDbContext` --references--> `Message`  [EXTRACTED]
  backend/Infrastructure/Database/ChatbotDbContext.cs → backend/Domain/Entities/Message.cs
- `AnthropicService` --implements--> `IAnthropicService`  [EXTRACTED]
  backend/Infrastructure/ExternalServices/AnthropicService.cs → backend/Domain/Interfaces/IAnthropicService.cs
- `ConversationRepository` --implements--> `IConversationRepository`  [EXTRACTED]
  backend/Infrastructure/Repositories/ConversationRepository.cs → backend/Domain/Interfaces/IConversationRepository.cs

## Import Cycles
- None detected.

## Communities (23 total, 2 thin omitted)

### Community 0 - "Domain.Entities"
Cohesion: 0.07
Nodes (30): CreateConversationUseCase, GetConversationsUseCase, GetMessagesUseCase, SendMessageUseCase, IAnthropicService, IConversationRepository, IMessageRepository, IUnitOfWork (+22 more)

### Community 1 - "cn"
Cohesion: 0.08
Nodes (29): App(), ChatHeader(), ChatInput(), ChatInputProps, EmptyState(), ErrorBanner(), ErrorBannerProps, MessageList() (+21 more)

### Community 2 - ".ExecuteAsync"
Cohesion: 0.06
Nodes (29): AbstractValidator, Result, ConversationResponse, CreateConversationRequest, MessageResponse, SendMessageRequest, SendMessageResponse, CancellationToken (+21 more)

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
Cohesion: 0.11
Nodes (23): MessageBubble(), MessageBubbleProps, formatMessageTime(), formatAssistantContent(), api, ApiError, createConversation(), getConversations() (+15 more)

### Community 7 - "Infrastructure.csproj"
Cohesion: 0.07
Nodes (29): net10.0, Microsoft.NET.Sdk, net10.0, Microsoft.NET.Sdk, net10.0, Microsoft.EntityFrameworkCore.Design (10.0.0), Microsoft.NET.Sdk, net10.0 (+21 more)

### Community 8 - "Conversation"
Cohesion: 0.08
Nodes (23): DateTime, Guid, ICollection, Conversation, DateTime, Guid, ICollection, User (+15 more)

### Community 9 - "Infrastructure.Database"
Cohesion: 0.09
Nodes (14): MigrationBuilder, ModelBuilder, InitialCreate, InitialCreate, MigrationBuilder, ModelBuilder, AddValueGeneratedNeverToIds, AddValueGeneratedNeverToIds (+6 more)

### Community 10 - "Message"
Cohesion: 0.11
Nodes (15): AnthropicClient, DateTime, Guid, Message, CancellationToken, IReadOnlyList, string, Task (+7 more)

### Community 11 - "components.json"
Cohesion: 0.09
Nodes (21): aliases, components, hooks, lib, ui, utils, iconLibrary, menuAccent (+13 more)

### Community 12 - "compilerOptions"
Cohesion: 0.10
Nodes (20): compilerOptions, allowImportingTsExtensions, composite, erasableSyntaxOnly, lib, module, moduleDetection, noEmit (+12 more)

### Community 13 - ".ExecuteAsync"
Cohesion: 0.16
Nodes (11): CancellationToken, Guid, IReadOnlyList, Task, CancellationToken, Guid, IReadOnlyList, Task (+3 more)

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
Cohesion: 0.50
Nodes (3): Guid, string, DefaultUser

## Knowledge Gaps
- **157 isolated node(s):** `net10.0`, `FluentValidation.DependencyInjectionExtensions (12.1.1)`, `Microsoft.NET.Sdk`, `net10.0`, `Microsoft.NET.Sdk` (+152 more)
  These have ≤1 connection - possible missing edges or undocumented components.
- **2 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `Infrastructure.Database` connect `Infrastructure.Database` to `Domain.Entities`, `Conversation`?**
  _High betweenness centrality (0.038) - this node is a cross-community bridge._
- **Why does `Message` connect `Message` to `Conversation`, `Domain.Entities`, `.ExecuteAsync`, `.ExecuteAsync`?**
  _High betweenness centrality (0.026) - this node is a cross-community bridge._
- **Why does `Conversation` connect `Conversation` to `Message`, `.ExecuteAsync`?**
  _High betweenness centrality (0.025) - this node is a cross-community bridge._
- **What connects `net10.0`, `FluentValidation.DependencyInjectionExtensions (12.1.1)`, `Microsoft.NET.Sdk` to the rest of the system?**
  _158 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Domain.Entities` be split into smaller, more focused modules?**
  _Cohesion score 0.07205387205387205 - nodes in this community are weakly interconnected._
- **Should `cn` be split into smaller, more focused modules?**
  _Cohesion score 0.08418367346938775 - nodes in this community are weakly interconnected._
- **Should `.ExecuteAsync` be split into smaller, more focused modules?**
  _Cohesion score 0.05758582502768549 - nodes in this community are weakly interconnected._