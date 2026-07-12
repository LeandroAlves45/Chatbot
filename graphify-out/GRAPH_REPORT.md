# Graph Report - C:\Users\Leandro Alves\Desktop\Projetos\Chatbot Project\Chatbot-project\Chatbot  (2026-07-11)

## Corpus Check
- cluster-only mode — file stats not available

## Summary
- 536 nodes · 708 edges · 59 communities (40 shown, 19 thin omitted)
- Extraction: 97% EXTRACTED · 3% INFERRED · 0% AMBIGUOUS · INFERRED: 24 edges (avg confidence: 0.8)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `4b081e55`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- .ExecuteAsync
- allow
- Domain.Entities
- Infrastructure
- .ExecuteAsync
- MCPConnection
- MCPConnection
- Conversation
- Infrastructure.Database.Migrations
- Message
- evaluation.py
- evaluation.py
- deny
- http
- get_field_info
- common.sh
- get_field_info
- .AddMessage
- ErrorHandlingMiddleware
- ValidationFilter
- DefaultUser
- extract_form_structure.py
- fill_pdf_form_with_annotations.py
- is_server_ready
- extract_form_structure.py
- fill_pdf_form_with_annotations.py
- is_server_ready
- block-dangerous-commands.sh
- context-recovery-ADJUSTED.sh
- protect-files-ADJUSTED.sh
- session-start.sh
- check_bounding_boxes.py
- check_bounding_boxes.py
- format-on-save.sh
- scan-secrets-ADJUSTED.sh
- warn-large-files-ADJUSTED.sh
- start-server.sh
- stop-server.sh
- context-inject.sh
- save-file-edit.sh
- save-observation.sh
- session-init.sh
- session-summary.sh
- start-server.sh
- stop-server.sh

## God Nodes (most connected - your core abstractions)
1. `allow` - 30 edges
2. `Domain.Entities` - 19 edges
3. `Domain.Interfaces` - 17 edges
4. `deny` - 15 edges
5. `Conversation` - 14 edges
6. `MCPConnection` - 13 edges
7. `MCPConnection` - 13 edges
8. `ChatbotDbContext` - 13 edges
9. `Application.DTOs` - 12 edges
10. `Infrastructure` - 12 edges

## Surprising Connections (you probably didn't know these)
- `main()` --calls--> `create_connection()`  [INFERRED]
  .claude/skills/mcp-builder/scripts/evaluation.py → .claude/skills/mcp-builder/scripts/connections.py
- `main()` --calls--> `create_connection()`  [INFERRED]
  .cursor/skills/mcp-builder/scripts/evaluation.py → .cursor/skills/mcp-builder/scripts/connections.py
- `fill_pdf_fields()` --calls--> `get_field_info()`  [INFERRED]
  .claude/skills/pdf/scripts/fill_fillable_fields.py → .claude/skills/pdf/scripts/extract_form_field_info.py
- `fill_pdf_fields()` --calls--> `get_field_info()`  [INFERRED]
  .cursor/skills/pdf/scripts/fill_fillable_fields.py → .cursor/skills/pdf/scripts/extract_form_field_info.py
- `CreateConversationUseCase` --references--> `IConversationRepository`  [EXTRACTED]
  backend/Application/UseCases/CreateConversationUseCase.cs → backend/Domain/Interfaces/IConversationRepository.cs

## Import Cycles
- None detected.

## Communities (59 total, 19 thin omitted)

### Community 0 - ".ExecuteAsync"
Cohesion: 0.05
Nodes (34): AbstractValidator, ConversationResponse, CreateConversationRequest, MessageResponse, SendMessageRequest, SendMessageResponse, CreateConversationUseCase, CancellationToken (+26 more)

### Community 1 - "allow"
Cohesion: 0.05
Nodes (37): hooks, Notification, PostToolUse, PreToolUse, SessionStart, permissions, allow, $schema (+29 more)

### Community 2 - "Domain.Entities"
Cohesion: 0.13
Nodes (16): GetMessagesUseCase, IMessageRepository, MessageRepository, Infrastructure.Repositories, WebApi.Filters, Application.DTOs, Tests.Unit.UseCases, WebApi.Endpoints (+8 more)

### Community 3 - "Infrastructure"
Cohesion: 0.07
Nodes (32): net10.0, Microsoft.NET.Sdk, net10.0, Microsoft.NET.Sdk, Infrastructure, net10.0, Microsoft.EntityFrameworkCore.Design (10.0.0), Microsoft.NET.Sdk (+24 more)

### Community 4 - ".ExecuteAsync"
Cohesion: 0.09
Nodes (20): Result, GetConversationsUseCase, CancellationToken, IReadOnlyList, Task, CancellationToken, Guid, IReadOnlyList (+12 more)

### Community 5 - "MCPConnection"
Cohesion: 0.09
Nodes (18): create_connection(), MCPConnection, MCPConnectionHTTP, MCPConnectionSSE, MCPConnectionStdio, ABC, Any, Lightweight connection handling for MCP servers. (+10 more)

### Community 6 - "MCPConnection"
Cohesion: 0.09
Nodes (18): create_connection(), MCPConnection, MCPConnectionHTTP, MCPConnectionSSE, MCPConnectionStdio, ABC, Any, Lightweight connection handling for MCP servers. (+10 more)

### Community 7 - "Conversation"
Cohesion: 0.10
Nodes (19): DateTime, Guid, ICollection, Conversation, DateTime, Guid, ICollection, User (+11 more)

### Community 8 - "Infrastructure.Database.Migrations"
Cohesion: 0.09
Nodes (13): MigrationBuilder, ModelBuilder, InitialCreate, InitialCreate, MigrationBuilder, ModelBuilder, AddValueGeneratedNeverToIds, AddValueGeneratedNeverToIds (+5 more)

### Community 9 - "Message"
Cohesion: 0.10
Nodes (17): AnthropicClient, DateTime, Guid, Message, CancellationToken, Guid, IReadOnlyList, Task (+9 more)

### Community 10 - "evaluation.py"
Cohesion: 0.17
Nodes (19): agent_loop(), evaluate_single_task(), extract_xml_content(), main(), parse_env_vars(), parse_evaluation_file(), parse_headers(), Anthropic (+11 more)

### Community 11 - "evaluation.py"
Cohesion: 0.17
Nodes (19): agent_loop(), evaluate_single_task(), extract_xml_content(), main(), parse_env_vars(), parse_evaluation_file(), parse_headers(), Anthropic (+11 more)

### Community 12 - "deny"
Cohesion: 0.13
Nodes (15): deny, Edit(**/backend/Infrastructure/Database/Migrations/*), Edit(**/docker-compose*.yml), Edit(**/.env), Edit(**/*.key), Edit(**/*.pem), Edit(**/secrets/**), Read(**/.env) (+7 more)

### Community 13 - "http"
Cohesion: 0.20
Nodes (9): ASPNETCORE_ENVIRONMENT, applicationUrl, commandName, dotnetRunMessages, environmentVariables, launchBrowser, profiles, http (+1 more)

### Community 14 - "get_field_info"
Cohesion: 0.31
Nodes (7): get_field_info(), get_full_annotation_field_id(), make_field_dict(), PdfReader, write_field_info(), fill_pdf_fields(), validation_error_for_field_value()

### Community 16 - "get_field_info"
Cohesion: 0.31
Nodes (7): get_field_info(), get_full_annotation_field_id(), make_field_dict(), PdfReader, write_field_info(), fill_pdf_fields(), validation_error_for_field_value()

### Community 17 - ".AddMessage"
Cohesion: 0.39
Nodes (3): Fact, ConversationTests, Tests.Unit.Domain

### Community 18 - "ErrorHandlingMiddleware"
Cohesion: 0.25
Nodes (6): Task, ErrorHandlingMiddleware, WebApi.Middleware, HttpContext, ILogger, RequestDelegate

### Community 19 - "ValidationFilter"
Cohesion: 0.29
Nodes (6): ValidationFilter, EndpointFilterDelegate, EndpointFilterInvocationContext, IEndpointFilter, IValidator, ValueTask

### Community 20 - "DefaultUser"
Cohesion: 0.50
Nodes (3): Guid, string, DefaultUser

### Community 21 - "extract_form_structure.py"
Cohesion: 0.67
Nodes (3): extract_form_structure(), main(), Extract form structure from a non-fillable PDF.  This script analyzes the PDF

### Community 22 - "fill_pdf_form_with_annotations.py"
Cohesion: 0.83
Nodes (3): fill_pdf_form(), transform_from_image_coords(), transform_from_pdf_coords()

### Community 23 - "is_server_ready"
Cohesion: 0.67
Nodes (3): is_server_ready(), main(), Wait for server to be ready by polling the port.

### Community 24 - "extract_form_structure.py"
Cohesion: 0.67
Nodes (3): extract_form_structure(), main(), Extract form structure from a non-fillable PDF.  This script analyzes the PDF

### Community 25 - "fill_pdf_form_with_annotations.py"
Cohesion: 0.83
Nodes (3): fill_pdf_form(), transform_from_image_coords(), transform_from_pdf_coords()

### Community 26 - "is_server_ready"
Cohesion: 0.67
Nodes (3): is_server_ready(), main(), Wait for server to be ready by polling the port.

## Knowledge Gaps
- **99 isolated node(s):** `context-recovery-ADJUSTED.sh script`, `format-on-save.sh script`, `scan-secrets-ADJUSTED.sh script`, `session-start.sh script`, `warn-large-files-ADJUSTED.sh script` (+94 more)
  These have ≤1 connection - possible missing edges or undocumented components.
- **19 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `Infrastructure.Database` connect `Domain.Entities` to `Infrastructure.Database.Migrations`, `Conversation`?**
  _High betweenness centrality (0.036) - this node is a cross-community bridge._
- **Why does `Message` connect `Message` to `.ExecuteAsync`, `.AddMessage`, `Domain.Entities`, `Conversation`?**
  _High betweenness centrality (0.025) - this node is a cross-community bridge._
- **Why does `Conversation` connect `Conversation` to `.ExecuteAsync`, `.AddMessage`, `.ExecuteAsync`, `Message`?**
  _High betweenness centrality (0.024) - this node is a cross-community bridge._
- **What connects `context-recovery-ADJUSTED.sh script`, `format-on-save.sh script`, `scan-secrets-ADJUSTED.sh script` to the rest of the system?**
  _141 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `.ExecuteAsync` be split into smaller, more focused modules?**
  _Cohesion score 0.05314009661835749 - nodes in this community are weakly interconnected._
- **Should `allow` be split into smaller, more focused modules?**
  _Cohesion score 0.05263157894736842 - nodes in this community are weakly interconnected._
- **Should `Domain.Entities` be split into smaller, more focused modules?**
  _Cohesion score 0.13063063063063063 - nodes in this community are weakly interconnected._