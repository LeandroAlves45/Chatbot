# Memory Index

## Estado Atual

**Sprint 1 concluído** (backend + frontend MVP Core).

**Sprint 2.1 — Streaming SSE concluído** (14 jul 2026). Ver [sessão de conclusão](Sessions/2026-07-14-sprint2-streaming-sse-completed.md).

**Sprint 2.2 — CRUD conversas, upload de imagem, toasts, animações concluído** (17 jul 2026). Ver [sessão de conclusão](Sessions/2026-07-17-sprint2.2-crud-media-completed.md). Rename/delete de conversas, anexo de imagem ao enviar mensagem, toasts (`sonner`) em erros de rename/delete, animações `tw-animate-css` na lista de conversas e mensagens, logo próprio da app (`/logo.svg`, corrigido nesta sessão — C recortado a transparente sem opacidade estava a desaparecer contra o fundo). `dotnet test` 34/34, `npm run test` 112/112.

**Sprint 3 — Redis/Cache concluído** (18 jul 2026). Ver [sessão de conclusão](Sessions/2026-07-18-sprint3-redis-cache-completed.md). Cache-aside em todos os use cases, `RedisCacheService` com fallback gracioso (RedisException absorvido, JSON corrompido tratado como cache miss), `NoOpCacheService` quando Redis não configurado, `/health` reporta estado do cache sem nunca devolver 503 só por causa dele. `dotnet test` 67/67, `npm run test` 115/115.

### Backend
- 4 endpoints: `POST/GET /api/conversations`, `GET/POST /api/conversations/{id}/messages`
- `POST .../messages` devolve **SSE** (`chunk`, `done`, `error`) via `TypedResults.ServerSentEvents`
- `SendMessageUseCase`: `PrepareAsync` (persiste user cedo) + `StreamAssistantReplyAsync` (`StreamEvent`)
- `AnthropicService.StreamClaudeAsync` com `Messages.CreateStreaming` (SDK 12.35.1)
- Swagger UI em Development
- `dotnet test` a passar

### Frontend
- Chat UI: Sidebar, MessageList, MessageBubble, ChatInput, EmptyState, ErrorBanner
- Zustand store: streaming incremental em `sendMessage` (mensagens `temp-` / `streaming-`, `AbortController` ao mudar conversa)
- `api.sendMessageStream` — fetch + ReadableStream + tradução de erros para PT
- **Testes automatizados: 72/72 a passar** (`npm run test`)
  - `format-date.test.ts`
  - `api.test.ts` (novo — SSE + tradução de erros)
  - `chat-stores.test.ts` (adaptado para streaming)
  - `ChatInput.test.tsx`
  - `MessageBubble.test.tsx`
- Smoke test manual: "Claude a escrever..." + texto progressivo confirmado na UI

### Hooks Cursor / Claude
- Cursor: `.cursor/hooks.json` + `cursor-protect-files.ps1` + `cursor-block-dangerous.ps1`
- Claude Code: `.claude/settings.json` sem `PreToolUse` (evita conflito); `run-hook.ps1` com `Exit-Allow` pronto para reactivação

## Próximos Passos

Sprint 3 concluída (Redis/cache). Avançar para Sprint 4 (coverage alvo 80%+, conforme golden rules do CLAUDE.md).

**Plano de hardening do Codex disponível, ainda não implementado** (21 jul 2026). Ver [resumo e veredito](project_codex_hardening_plan.md) — 11 documentos em `docs/ultimos_ajustes/`, branch `fix/final-hardening`, ordem obrigatória 01→10. Decisão já tomada: migrar anexos para Supabase Storage privado (resolve [gotcha do Render](gotcha_render_ephemeral_upload_storage.md)). Candidato natural a preceder ou fundir com o Sprint 4.

## Gotchas / Notas Importantes

- [OpenApi vulnerability sem correção possível](gotcha_openapi_vulnerability.md) — Microsoft.OpenApi 2.0.0 (NU1903) preso por breaking change no source generator do AspNetCore.OpenApi
- [EF Design precisa estar no startup project](gotcha_ef_design_startup_project.md) — dotnet ef falha se Microsoft.EntityFrameworkCore.Design só estiver em Infrastructure, tem de estar também em WebApi
- [Smart App Control bloqueava dotnet ef](gotcha_smart_app_control.md) — Windows 11 SAC bloqueava DLLs locais não assinadas; resolvido desactivando SAC + reboot
- [Forma real do SDK Anthropic diverge do pseudocódigo](gotcha_anthropic_sdk_shape.md) — ClientOptions, MessageParam/MessageCreateParams como objetos, ContentBlock como union type, colisão de nome Message com Domain.Entities.Message
- [EF Core + Guid client-generated causa DbUpdateConcurrencyException](gotcha_efcore_client_generated_guid_concurrency.md) — PKs Guid geradas em C# (não pela BD) precisam de `ValueGeneratedNever()` explícito, senão EF pode tentar UPDATE em vez de INSERT em entidades novas adicionadas via navegação
- [Uploads locais não persistem no Render](gotcha_render_ephemeral_upload_storage.md) — `wwwroot/uploads` é adequado para desenvolvimento, mas produção exige object storage ou um persistent disk deliberadamente configurado
- Hooks Claude vs Cursor: protocolos JSON diferentes — `PreToolUse` em `.claude/settings.json` bloqueia Cursor Agent; usar `.cursor/hooks.json` para o Cursor
- Convenção de idiomas: backend em inglês (código, erros técnicos e payloads da API); frontend em português de Portugal para o utilizador final. `services/api.ts` traduz códigos SSE/HTTP estáveis para PT antes de entregar mensagens ao store; stores e componentes não mostram diretamente `error.message` vindo do backend.
- Um `.svg` exportado do Inkscape pode ser só um wrapper `<image xlink:href="data:image/png;base64,...">` à volta de um PNG — continua raster, não vetorial. Extrair o base64 e inspecionar antes de assumir nitidez infinita.
- DTOs de teste que desserializam JSON: não baixar a propriedade C# para lowercase só para bater certo com a chave JSON (ex.: `public string cache`). Usar PascalCase + `[JsonPropertyName("cache")]` explícito — o mapping fica visível no código em vez de escondido na casing.
