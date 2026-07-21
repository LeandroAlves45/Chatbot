# Plano de hardening do Codex (docs/ultimos_ajustes/)

## Contexto

O Codex fez uma revisão final ao Chatbot (21 jul 2026) e deixou 11 documentos em
`docs/ultimos_ajustes/` com um plano de correção de 20 achados, para implementar na branch
`fix/final-hardening`. **Ainda não foi implementado** — só documentado. Claude validou as
alegações contra o código real (agente Explore) antes de aceitar o plano.

## Estado da validação

Gaps confirmados como reais no código atual:

- `Result<T>.ErrorMessage` é `string?` comparado com `==` em `ConversationEndpoints.cs:117`
  (e outros pontos) — não há erro tipado. Doc 01 propõe `Error`/`ErrorType`.
- `AnthropicService.StreamClaudeAsync` só envia `Content` (string); `Message.ImageUrl` nunca
  é lido — imagens são guardadas mas nunca chegam ao Claude. Doc 03 corrige.
- Zero rate limiting no backend (`grep -rn "RateLimit" backend` sem resultados). Doc 04.
- `GetMessagesUseCase` devolve a conversa inteira sem paginação. Doc 05.
- CI (`ci.yml`) só corre em `push: main` — uma feature branch nunca é validada antes do PR.
  `passWithNoTests: true` em `vite.config.ts` mascara suites vazias. Doc 09.
- `parseSseBlock` no frontend faz `split('\n')` sem tratar CRLF explicitamente. Doc 06.

Ponto que o Codex descreve como gap mas já existe parcialmente: já há `IImageStorageService`
+ `LocalImageStorageService` + `wwwroot/uploads` + `UseStaticFiles()` a funcionar em
desenvolvimento. A doc 02 não está a inventar armazenamento do zero — está a substituir a
solução local (que não sobrevive a deploys no Render, ver
[[gotcha_render_ephemeral_upload_storage]]) por Supabase Storage privado, resolvendo também
ownership e validação binária dos anexos.

## Decisão tomada (21 jul 2026)

Confirmado avançar com Supabase Storage privado como solução de armazenamento de anexos em
produção (doc 02), aceite explicitamente pelo utilizador. Os docs 03, 06, 07, 08 dependem
desta base e seguem sem alteração de direção.

## Ordem obrigatória de implementação (definida pelo Codex)

01 Contratos Domain/Application → 02 Attachments privados (Supabase Storage) → gerar/rever
migration `AddPrivateAttachments` → 03 Multimodal Anthropic → build+testes → 04 API hardening
(rate limit, gate de concorrência SSE, quota) → 05 Histórico/cache/observabilidade → 06
Frontend streaming/acessibilidade → 07 Testes backend → 08 Testes frontend → 09 CI para
`fix/final-hardening` → 10 Validação final.

Não avançar para o documento seguinte com uma validação relevante em falha.

## Critério de conclusão do Codex

Só fica concluído quando: todas as validações do doc 10 passam, anexo não é descarregável
sem JWT, anexo de outra conversa não é reutilizável, mensagens só-imagem funcionam, imagens
chegam efetivamente ao Claude, resposta vazia produz evento SSE de erro, rate limits devolvem
429, CI passa em `fix/final-hardening` e no PR para `main`, sem secrets nem artefactos
temporários no diff.

## Secrets novos necessários

`Storage__SupabaseUrl`, `Storage__SecretKey`, `Storage__Bucket` — via user-secrets em dev,
nunca em `appsettings.json` nem versionados. Ver ficheiro protegido `.env*` nas golden rules.
