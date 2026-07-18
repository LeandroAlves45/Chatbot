# Sprint 3 — Redis/Cache concluído (18 jul 2026)

## Estado final

- `dotnet test` → **67/67** a passar (`backend/Tests/Tests.csproj`)
- `npm run test` → **115/115** a passar (frontend)
- Testes manuais/visuais e Redis em Docker já confirmados pelo utilizador antes desta sessão

## O que foi entregue

- Cache-aside consistente em todos os use cases de leitura/escrita: `GetConversationsUseCase`, `GetMessagesUseCase`, `CreateConversationUseCase`, `RenameConversationUseCase`, `DeleteConversationUseCase`, `SendMessageUseCase`
- `ICacheService` (Application.Abstractions) com contrato de falha silenciosa — nunca lança por indisponibilidade do Redis
- `RedisCacheService`: `RedisException` absorvido e logado (fallback), `JsonException` tratado como cache miss com auto-limpeza da entrada corrompida; erros de programação (chave vazia, TTL inválido, cancelamento) continuam a propagar
- `NoOpCacheService` quando Redis não está configurado
- `CacheKeys` centraliza chaves e TTLs (`ConversationsList` 30min, `ConversationsMessages` 1h)
- `SendMessageUseCase` invalida cache duas vezes (após persistir a mensagem do user e depois da resposta do assistente) — decisão tomada numa sessão anterior para não deixar cache desatualizado durante o streaming
- `/health` reporta estado do Redis (`connected` / `unavailable` / `disabled`) sem nunca devolver 503 só por causa da cache — só a BD indisponível causa 503
- Testes de integração novos: `RedisCacheServiceTests`, `RedisCacheServiceFallbackTests` (Testcontainers, container parado a meio do teste para simular falha), `HealthEndpointTests` (WebApplicationFactory com `IHealthStatusService` mockado)

## Correções aplicadas nesta sessão

1. **`HealthEndpointTests.cs`**: a DTO de teste tinha uma propriedade pública `cache` em minúsculas só para bater certo com a chave JSON — nomenclatura C# incorreta a esconder um mapping. Corrigido para `public string Cache` com `[JsonPropertyName("cache")]` explícito. Testes continuam a passar (67/67) — o atributo já resolvia o mapping independentemente da propriedade estar em PascalCase.
2. Removidos os comentários `// Arrange` / `// Act` / `// Assert` de `ChatInput.test.tsx`, `MessageBubble.test.tsx` e `chat-stores.test.ts` (só nestes três, por decisão do utilizador — eram o único ficheiro com essa convenção, inconsistente com `api.test.ts`). Mantida a separação por linha em branco, sem substituir por comentários explicativos ("why").

## Sprint 3 — FINALIZADO

- [x] Redis configurado (Docker + `RedisCacheService` + fallback)
- [x] Cache-aside em todos os use cases
- [x] `/health` reporta estado do cache
- [x] Testes unitários e de integração a cobrir cache, fallback e health
- [x] `dotnet test` 67/67, `npm run test` 115/115
- [x] Testes visuais/manuais confirmados pelo utilizador

**Finalizado.**

## Próximos passos

Avançar para Sprint 4 (coverage alvo 80%+, conforme golden rules do CLAUDE.md).
