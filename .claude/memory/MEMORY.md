# Memory Index

## Estado Atual

**Sprint 1 concluído** (backend + frontend MVP Core).

### Backend
- 4 endpoints implementados e testados: `POST/GET /api/conversations`, `GET/POST /api/conversations/{id}/messages`
- Resposta real do Claude com persistência em PostgreSQL
- Swagger UI em Development
- `dotnet test` a passar

### Frontend
- Chat UI: Sidebar, MessageList, MessageBubble, ChatInput, EmptyState, ErrorBanner
- Zustand store: `loadConversations`, `selectConversation`, `createConversation`, `startNewConversation`, `sendMessage`
- **Testes automatizados: 65/65 a passar** (`npm run test`)
  - `format-date.test.ts`
  - `chat-stores.test.ts`
  - `ChatInput.test.tsx`
  - `MessageBubble.test.tsx`

### Hooks Cursor / Claude
- Cursor: `.cursor/hooks.json` + `cursor-protect-files.ps1` + `cursor-block-dangerous.ps1`
- Claude Code: `.claude/settings.json` sem `PreToolUse` (evita conflito); `run-hook.ps1` com `Exit-Allow` pronto para reactivação

## Próximos Passos

Sprint 2 — UX e Imagens: streaming SSE, upload de imagens, delete/rename conversas, toasts de erro.

## Gotchas / Notas Importantes

- [OpenApi vulnerability sem correção possível](gotcha_openapi_vulnerability.md) — Microsoft.OpenApi 2.0.0 (NU1903) preso por breaking change no source generator do AspNetCore.OpenApi
- [EF Design precisa estar no startup project](gotcha_ef_design_startup_project.md) — dotnet ef falha se Microsoft.EntityFrameworkCore.Design só estiver em Infrastructure, tem de estar também em WebApi
- [Smart App Control bloqueava dotnet ef](gotcha_smart_app_control.md) — Windows 11 SAC bloqueava DLLs locais não assinadas; resolvido desactivando SAC + reboot
- [Forma real do SDK Anthropic diverge do pseudocódigo](gotcha_anthropic_sdk_shape.md) — ClientOptions, MessageParam/MessageCreateParams como objetos, ContentBlock como union type, colisão de nome Message com Domain.Entities.Message
- [EF Core + Guid client-generated causa DbUpdateConcurrencyException](gotcha_efcore_client_generated_guid_concurrency.md) — PKs Guid geradas em C# (não pela BD) precisam de `ValueGeneratedNever()` explícito, senão EF pode tentar UPDATE em vez de INSERT em entidades novas adicionadas via navegação
- Hooks Claude vs Cursor: protocolos JSON diferentes — `PreToolUse` em `.claude/settings.json` bloqueia Cursor Agent; usar `.cursor/hooks.json` para o Cursor
