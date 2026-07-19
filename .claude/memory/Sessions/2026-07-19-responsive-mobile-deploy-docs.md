# Sessão 2026-07-19 — Responsividade Mobile + Docs de Deploy

## O que foi feito

### 1. Frontend responsivo para telemóvel (implementado e verificado)

Diagnóstico: zero breakpoints em toda a app; sidebar fixa de 280px deixava ~95px
para o chat num ecrã de 375px.

Alterações (padrão drawer off-canvas, mobile-first, breakpoint `md`):

- `App.tsx` — estado `isSidebarOpen`, botão hamburger (`md:hidden`, absolute top-left),
  `h-screen` → `h-dvh` (barra de URL mobile), ErrorBanner com `pl-14` mobile para não
  ficar sob o hamburger.
- `Sidebar.tsx` — props opcionais `isOpen`/`onClose` (defaults mantêm testes existentes
  sem alteração); em mobile é drawer `fixed` com `translate-x` + backdrop `bg-black/50`;
  em `md+` volta a `static` sempre visível. Fecha ao selecionar conversa ou criar nova.
- `ChatHeader.tsx` — `pl-14 pr-4 md:px-7` (espaço para o hamburger).
- `MessageList.tsx` / `ChatInput.tsx` / `EmptyState.tsx` — `px-4 md:px-7`.
- `ChatInput` textarea — `text-[16px] md:text-[14.5px]` (evita zoom automático do iOS
  em inputs < 16px).
- `MessageBubble` — bolha user `max-w-[88%] md:max-w-[78%]`.

Verificação: `npm run build` limpo, **119/119 testes**, e verificação visual com
Playwright a 375px (drawer fechado + aberto) e 1280px (desktop intacto).

### 2. Docs de deploy criados em `docs/deploy/`

- `00-visao-geral.md` — arquitetura, Render vs Railway vs Azure (recomendado: Render), checklist global
- `01-preparacao.md` — Dockerfile multi-stage, CORS configurável (hoje está hardcoded
  a localhost:5173 no Program.cs — **pré-requisito de deploy**), migrations no arranque
  em Production, tabela de env vars
- `02-backend-render.md` — Postgres + Key Value (Redis) + Web Service Docker, passo a passo
- `03-frontend-render.md` — Static Site, `VITE_API_URL` (embebida no build!), fecho do CORS, rewrite SPA
- `04-verificacao-pos-deploy.md` — 8 smoke tests, limitações free tier, rollback

## Gotchas novos

- Playwright MCP grava screenshots na **raiz do repo** (não em `.playwright-mcp/`) —
  apagar depois de usar.
- Formatter (hook PostToolUse) reformata ficheiros após Edit — diagnostics de IDE
  intermédios podem ser falsos alarmes; confirmar com `npm run build`.

## Pendente / próximos passos

- Deploy em si é manual (utilizador segue os docs); alterações de código do passo 01
  (Dockerfile, CORS, migrations) **ainda não foram feitas** — só documentadas.
- Coverage Sprint 4 em curso no Codex (paralelo a esta sessão).
