# Sessão 2026-07-14 — Sprint 2.1 Streaming SSE concluído

## Contexto

Sub-sprint de streaming SSE do Sprint 2 (UX e Imagens). Escopo limitado a SSE — sem CRUD de conversas, upload de imagens nem toasts.

## O que foi entregue

### Backend
- `IAnthropicService.StreamClaudeAsync` substitui `CallClaudeAsync`
- `StreamEvent<TDone>` para chunks, done e error ao longo do tempo
- `SendMessageUseCase` dividido em `PrepareAsync` + `StreamAssistantReplyAsync` com `SafelyStream`
- `AnthropicService` usa `Messages.CreateStreaming` (SDK 12.35.1)
- `POST /api/conversations/{id}/messages` devolve SSE nativo via `TypedResults.ServerSentEvents` + `SseItem<object>`
- Persistência antecipada da mensagem do utilizador; resposta parcial do assistant descartada em falha/cancelamento

### Frontend
- `api.sendMessageStream` — fetch + ReadableStream + parsing SSE manual
- Tradução de erros HTTP/SSE para português em `services/api.ts`
- `chat-store.ts` — mensagens otimistas, draft do assistant, crescimento incremental, cancelamento ao mudar de conversa
- Testes: `api.test.ts` (novo) + `chat-stores.test.ts` adaptado para streaming

## Validações técnicas confirmadas

- SDK Anthropic: `CreateStreaming(parameters, cancellationToken)` → `IAsyncEnumerable<RawMessageStreamEvent>`
- .NET 10: `TypedResults.ServerSentEvents(IAsyncEnumerable<SseItem<T>>)` disponível no projeto

## Testes

- `dotnet test` — a passar
- `npm run test` — **72/72** a passar (inclui 6 testes novos em `api.test.ts` e 14 em `sendMessageStream` no store)
- Smoke test manual na UI: "Claude a escrever..." + texto a crescer progressivamente confirmado

## Fora de escopo (Sprint 2 restante)

- Upload de imagens
- PATCH/DELETE conversas
- Toast notifications
- Motion animations / loading skeletons

## Próximos passos

Escolher próxima fatia do Sprint 2 (imagens, CRUD conversas, ou UX polish) ou avançar para Sprint 3 conforme prioridade.
