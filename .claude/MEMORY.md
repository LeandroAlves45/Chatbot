# Memory

Conhecimento persistente do projeto que não cabe no CLAUDE.md (regras) nem no tasks/todo.md (plano da tarefa atual).
Atualizar sempre que se tomar uma decisao relevante ou se descobrir algo que vale a pena nao perder entre sessoes.

## Estado Atual

Sprint: 1 (MVP Core) - ainda nao iniciado, projeto em fase de setup.
Ultima alteracao relevante: auditoria completa de .claude/.cursor/.vscode (2026-07-07) - renomeacao CPA->Chatbot, limpeza de residuos do projeto anterior (Analytics SaaS), correcao de inconsistencias factuais.

## Decisoes Tomadas

- Sem autenticacao no MVP. Utilizador unico, uso pessoal.
- Redis so entra em Sprint 3. Nao implementar cache antes disso.
- Nome do projeto e "Chatbot" (nome da pasta do repo). Backend em `backend/` com projectos `Domain`, `Application`, `Infrastructure`, `WebApi`, `Tests` (não prefixo Chatbot.*).
- Mapeamento Entity<->DTO e manual (extension methods tipo `entity.ToDto()`), sem AutoMapper. Removido da lista de dependencias em project.md.
- `sprints.md` e a fonte unica de verdade para sprints; `sprint-breakdown.md` foi removido por ser duplicado com risco de divergencia.
- PostgreSQL e o unico motor de BD em todos os ambientes (dev via Docker, producao via Neon). Removida referencia a SQLite em dev de database-schema.md, que estava incorreta.

## Gotchas / Notas Importantes

- `.claude/hooks/*-ADJUSTED.sh` foram herdados de um template de outro projeto (Analytics SaaS com Supabase e Stripe). Foram corrigidos para EF Core e removida a logica Supabase-specific. Se aparecerem novas referencias a Supabase, Stripe ou workspaceId em ficheiros de config, e sinal de copy-paste de outro projeto.
- `Chatbot.Frontend` é o unico projeto com ESLint/Prettier. O backend e C#, formatado com `dotnet format`.
- Auditoria de 2026-07-07 encontrou 8 skills em `.claude/skills/` (e espelho em `.cursor/skills/`) com nomes de pasta genericos mas conteudo copiado de um projeto anterior "Analytics SaaS" (Stripe, Supabase, TimescaleDB, BullMQ/Redis, k6). 6 foram reescritas para o stack real do Chatbot (supabase-postgres-best-practices -> agora sobre EF Core; design-is -> agora sobre UI de chat pessoal em vez de dashboard de observabilidade; error-handling -> Result<T> + streaming SSE; testing -> xUnit/Moq + Vitest; database-migrations -> EF Core Migrations; performance-reviewer -> performance realista de app pessoal, sem load testing). 2 foram removidas por nao terem equivalente no projeto (stripe-billing-integration, load-testing-capacity). Foi tambem encontrado e removido um ficheiro orfao `SKILL (2).md` em performance-reviewer com conteudo de TimescaleDB.
- A skill `.claude/skills/security/SKILL.md` (API Security Specialist, assume OAuth2/JWT) e os agents `.claude/agents/engineering-caching-session-architect.md` e `.claude/agents/security-api-security-specialist.md` NAO foram alterados - sao prematuros para o MVP atual (sem auth, sem Redis ainda) mas ficam guardados para Sprint 3/4 quando Redis/auth forem introduzidos. Nao invocar antes disso.
- `rules/security.md` e `rules/error-handling.md` tinham `paths:` no frontmatter apontando para estrutura Node/Express (`src/api/**`, `**/controllers/**`, `**/routes/**`) - corrigido para `backend/WebApi/**`, `backend/Application/**`, `backend/Infrastructure/**`.
- Estrutura backend adoptada: projectos em `backend/` com nomes curtos (`Domain`, `Application`, `Infrastructure`, `WebApi`, `Tests`). Documentação actualizada em 2026-07-07.
- `scan-secrets-ADJUSTED.sh` tinha um bloco de deteccao de chaves Stripe com comentario "ADJUSTED FOR PT MANAGER" (nome de outro projeto) - removido o bloco Stripe e corrigido o comentario.
- `settings.json` allow list tinha so `docker-compose *` (v1, com hifen); adicionado tambem `docker compose *` (v2, sem hifen, sintaxe atual).

## Perguntas em Aberto

- (por preencher)
