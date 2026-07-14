# Sessão 2026-07-13 — Planeamento Sprint 2 (Streaming SSE)

## Contexto

Sprint 1 dado como finalizado pelo utilizador (backend MVP core + frontend Chat UI, ambos completos e testados). Sessão dedicada a planear o Sprint 2, em plan mode, sem escrever código.

## O que foi feito

1. Análise do estado do projeto: grafo `/graphify` já existente cobria todo o home directory (muito ruidoso, incluía plugins/skills não relacionados) — optou-se por explorar diretamente os ficheiros do repositório (backend `Domain`/`Application`/`Infrastructure`/`WebApi`, frontend `components`/`stores`/`services`/`test`) em vez de confiar no grafo global.
2. Descoberta: o frontend já estava significativamente mais avançado do que a memória indicava (App.tsx real implementado, não só placeholder; componentes de chat completos; testes Vitest para stores e components já existentes).
3. Via `AskUserQuestion`, confirmado com o utilizador que o Sprint 2 é **apenas streaming SSE** — não CRUD de conversas, não upload de imagens (ambos ficam para sprints futuros, documentados como fora de escopo).
4. Despachado um agente `Plan` para desenhar a arquitetura de streaming (contrato SSE, mudança de `IAnthropicService`, divisão do `SendMessageUseCase`, consumo no frontend via `fetch`+`ReadableStream`, testes).
5. Criados 9 ficheiros de pseudocódigo em `docs/sprints/sprint2-streaming-sse/`, seguindo o mesmo formato dos docs do Sprint 1 (`docs/sprint_concluidos/sprint1.5/`): overview + um ficheiro por camada (Domain → StreamEvent DTO → Infrastructure → Application (use case dividido) → WebApi (endpoint SSE) → Frontend api.ts → Frontend store → testing checklist).

## Decisões de arquitetura tomadas no plano

- Substituir `IAnthropicService.CallClaudeAsync` por `StreamClaudeAsync` (não duplicar).
- Reutilizar a mesma rota `POST /api/conversations/{id}/messages`, agora sempre SSE (não criar endpoint `/stream` paralelo).
- Dividir `SendMessageUseCase` em `PrepareAsync` (síncrono, `Result<T>`, persiste mensagem do user cedo) + `StreamAssistantReplyAsync` (streaming, novo tipo `StreamEvent<TDone>` em vez de `Result<T>`).
- Se o streaming falhar/for cancelado a meio, descartar o texto parcial do assistant (não persistir).
- Erro do evento SSE usa `{ error: { code, message } }`, divergindo deliberadamente da forma `{ error: string }` usada no resto da API (débito técnico já conhecido, não resolvido nesta sprint).

## Riscos identificados (por confirmar antes de codificar)

1. Forma exata da API de streaming do SDK NuGet `Anthropic` (nome do método/parâmetro de streaming não confirmado — pseudocódigo assume `CreateStream`/`Stream = true`).
2. Se `Results.ServerSentEvents`/`TypedResults.ServerSentEvents` nativo já existe em Minimal APIs no .NET 10 do projeto (plano desenhou um fallback manual via `HttpContext.Response` caso não exista).

## Próximos passos

~~Utilizador deve rever `docs/sprints/sprint2-streaming-sse/00-sprint-2-overview.md` e os restantes ficheiros, confirmar os dois riscos técnicos acima, e começar a implementação seguindo a ordem Domain → Application → Infrastructure → WebApi → Frontend.~~

**Concluído em 14 jul 2026** — ver [2026-07-14-sprint2-streaming-sse-completed.md](./2026-07-14-sprint2-streaming-sse-completed.md). Riscos técnicos confirmados (`CreateStreaming`, `TypedResults.ServerSentEvents`).
