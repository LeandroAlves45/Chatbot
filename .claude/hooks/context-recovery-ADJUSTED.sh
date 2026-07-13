#!/bin/bash
# Re-injects critical project rules after context compaction.
# Used as a SessionStart hook with matcher "compact".
#
# When Claude's context window fills up, compaction summarises the conversation
# and loses specific details. This hook restores non-negotiable project rules
# so Claude stays aligned even after compaction.

find_project_root() {
  local dir="$PWD"
  while [ "$dir" != "/" ]; do
    if [ -d "$dir/.claude" ] || [ -d "$dir/.git" ]; then
      echo "$dir"
      return
    fi
    dir=$(dirname "$dir")
  done
  echo "$PWD"
}

ROOT=$(find_project_root)

# Git commands only if in a git repository
CONTEXT=""
if [ -d "$ROOT/.git" ]; then
  BRANCH=$(git -C "$ROOT" rev-parse --abbrev-ref HEAD 2>/dev/null)
  if [ -n "$BRANCH" ] && [ "$BRANCH" != "HEAD" ]; then
    CONTEXT="Branch: $BRANCH"
  fi

  LAST_COMMIT=$(git -C "$ROOT" log --oneline -1 2>/dev/null)
  if [ -n "$LAST_COMMIT" ]; then
    CONTEXT="$CONTEXT | Last commit: $LAST_COMMIT"
  fi

  CHANGES=$(git -C "$ROOT" status --porcelain 2>/dev/null | wc -l | tr -d ' ')
  if [ "$CHANGES" -gt 0 ] 2>/dev/null; then
    CONTEXT="$CONTEXT | Uncommitted changes: $CHANGES files"
  fi
fi

cat <<'RULES'
=== CONTEXT RECOVERED AFTER COMPACTION ===

CRITICAL PROJECT RULES (Chatbot Project)
Backend: C# 14, .NET 10, ASP.NET Core, Entity Framework Core, PostgreSQL, Redis (Sprint 3+)
Frontend: React 19, TypeScript, Vite, shadcn/ui, Zustand
Projeto pessoal, um unico utilizador, sem autenticacao no MVP

1. CLEAN ARCHITECTURE - MANDATORY
   Ordem de camadas: Domain -> Application -> Infrastructure -> WebApi
   Domain: entidades puras e regras de negocio, zero dependencias externas
   Application: use cases + interfaces (contratos) + DTOs
   Infrastructure: repositories, EF Core, AnthropicService (chamada real a API)
   WebApi: Minimal APIs, middleware, Dependency Injection
   NUNCA colocar logica de negocio em Endpoints
   NUNCA deixar use cases saberem detalhes de HTTP ou base de dados
   Regra de dependencia: dependencias apontam sempre para dentro

2. DATABASE MIGRATIONS - NON-NEGOTIABLE
   Criar migrations via: dotnet ef migrations add {nome} --project backend/Infrastructure --startup-project backend/WebApi
   Aplicar migrations via: dotnet ef database update
   NUNCA editar um ficheiro de migration existente (pode ja ter corrido em producao)
   Nova feature = nova migration

3. ERROR HANDLING
   Application layer usa Result<T> pattern. Nunca lanca exception para fluxo normal
   Exceptions apenas para erros inesperados (null references, ligacao a DB quebrada)
   Middleware global trata excecoes e devolve 500 sem stack trace ao cliente

4. TESTING REQUIREMENTS
   xUnit no backend
   Domain: testes sem mocks, logica pura
   Application: testes com mocks de Repository
   Infrastructure: testes com database em memoria
   WebApi: testes de integracao com WebApplicationFactory
   Correr antes de marcar tarefa concluida: dotnet test

5. SECURITY
   ANTHROPIC_API_KEY sempre em environment variable, nunca no codigo ou no frontend
   Input validation com Fluent Validation na Application layer
   CORS restrito ao origin do frontend
   Nunca logar senhas, tokens ou API keys
   HTTPS forcado em producao

6. CACHING (Redis, a partir do Sprint 3)
   Padrao: Redis first -> cache miss -> DB -> set TTL
   Cache de conversations recentes 30 min, mensagens da conversation aberta 1 hora
   Fallback: se Redis estiver em baixo, continuar a funcionar sem cache

7. GIT WORKFLOW
   Feature branches, conventional commits
   Testes tem de passar antes de commit

COMMANDS:
  dotnet run --project backend/WebApi                                  # Start backend
  dotnet test backend/Tests                                            # Run backend tests
  dotnet ef migrations add {nome} --project backend/Infrastructure --startup-project backend/WebApi       # Create migration
  dotnet ef database update --project backend/Infrastructure --startup-project backend/WebApi          # Apply migrations
  npm run dev                                                       # Start frontend
  npm run test                                                      # Run frontend tests
RULES

[ -n "$CONTEXT" ] && echo "" && echo "Current state: $CONTEXT"

if [ -f "$ROOT/.claude/CLAUDE.md" ]; then
  echo ""
  echo "=== CLAUDE.md (re-injected) ==="
  cat "$ROOT/.claude/CLAUDE.md"
elif [ -f "$ROOT/CLAUDE.md" ]; then
  echo ""
  echo "=== CLAUDE.md (re-injected) ==="
  cat "$ROOT/CLAUDE.md"
fi

echo ""
echo "=== END CONTEXT RECOVERY ==="
exit 0