<div align="center">

<img src="frontend/public/logo.svg" alt="Chatbot logo" width="96" />

# Chatbot

A personal, single-user chat client for Claude — streaming responses, conversation
history, and image attachments, built on .NET 10 + React 19 with Clean Architecture.

[![CI](https://github.com/LeandroAlves45/Chatbot/actions/workflows/ci.yml/badge.svg)](https://github.com/LeandroAlves45/Chatbot/actions/workflows/ci.yml)
[![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet)](backend)
[![React](https://img.shields.io/badge/React-19-61DAFB?logo=react&logoColor=black)](frontend)
[![License](https://img.shields.io/badge/license-All%20Rights%20Reserved-red)](LICENSE.md)

[**Live Demo**](https://chatbot-tau-jade-35.vercel.app)

</div>

---

## Overview

This is a personal portfolio project: a self-hosted ChatGPT-style client for the
Claude API. No multi-tenant auth, no SaaS ambitions — a single-user app built to be a
clean, well-tested reference of a modern .NET + React stack, developed sprint by sprint
end-to-end (backend, frontend, caching, tests, CI).

**Highlights**

- Real-time streaming responses via **Server-Sent Events** (SSE)
- Conversation history with rename/delete, and image attachments per message
- Supabase authentication restricted to the configured portfolio owner
- **Redis** cache-aside layer with graceful fallback (Redis outage never breaks the app)
- Clean Architecture backend (Domain → Application → Infrastructure → WebApi)
- Automated test suite on both backend (xUnit) and frontend (Vitest + RTL)

## Screenshots

<div align="center">
<table>
<tr>
<td align="center" width="50%">
<img src="frontend/public/screenshot1.png" alt="Chat conversation with streaming response" width="100%" />
<br><sub>Conversation view with a streamed reply</sub>
</td>
<td align="center" width="50%">
<img src="frontend/public/screenshot2.png" alt="Empty state with recent conversations" width="100%" />
<br><sub>Empty state and conversation sidebar</sub>
</td>
</tr>
</table>

<img src="frontend/public/screenshot3.png" alt="Swagger UI for the Chatbot API" width="70%" />
<br><sub>Login Page UI</sub>
</div>

## Tech Stack

| Layer          | Technology                                                                        |
| -------------- | --------------------------------------------------------------------------------- |
| Backend        | C# 14, .NET 10, ASP.NET Core (Minimal APIs), Entity Framework Core                |
| Database       | PostgreSQL 15                                                                     |
| Cache          | Redis 7 (cache-aside, optional — app degrades gracefully without it)              |
| AI Provider    | Anthropic Claude API (official .NET SDK, streaming)                               |
| Authentication | Supabase Auth with backend JWT validation and a single-user allowlist             |
| Frontend       | React 19, TypeScript, Vite, shadcn/ui, Zustand, Tailwind CSS                      |
| Testing        | xUnit + Moq + Testcontainers (backend), Vitest + React Testing Library (frontend) |
| CI             | GitHub Actions                                                                    |

## Architecture

Backend follows **Clean Architecture** — dependencies always point inward:

```
Domain  <──  Application  <──  Infrastructure
                  ▲                   ▲
                  └──────  WebApi  ───┘
```

- **Domain** — entities and business rules, no external dependencies (`Conversation`,
  `Message`, invariant validation).
- **Application** — use cases, DTOs, `Result<T>` pattern, abstractions
  (`ICacheService`, `IConversationRepository`, `IAnthropicService`) — depends only on Domain.
- **Infrastructure** — EF Core repositories, Redis cache, Anthropic SDK client, local
  image storage — implements the Application abstractions.
- **WebApi** — Minimal API endpoints, validation filters, SSE mapping, health checks —
  the composition root.

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js 22+](https://nodejs.org)
- [Docker](https://www.docker.com/) (for PostgreSQL + Redis)
- An [Anthropic API key](https://console.anthropic.com/)
- A [Supabase](https://supabase.com/) project with one configured user

### 1. Start infrastructure

```bash
docker compose up -d
```

Spins up PostgreSQL (`localhost:5436`) and Redis (`localhost:6379`).

### 2. Backend

Configure secrets via [.NET User Secrets](https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets)
(never committed, never hardcoded):

```bash
cd backend
dotnet user-secrets set "ANTHROPIC_API_KEY" "sk-ant-..." --project WebApi
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5436;Database=chatbot;Username=postgres;Password=postgres" --project WebApi
dotnet user-secrets set "ConnectionStrings:Redis" "localhost:6379" --project WebApi
dotnet user-secrets set "Authentication:SupabaseUrl" "https://your-project.supabase.co" --project WebApi
dotnet user-secrets set "Authentication:AllowedUserId" "your-supabase-user-uuid" --project WebApi

dotnet ef database update --project Infrastructure --startup-project WebApi
dotnet run --project WebApi
```

API available at `https://localhost:xxxx/swagger` in Development.

### 3. Frontend

```bash
cd frontend
npm install
cp .env.example .env.local
npm run dev
```

Set `VITE_API_URL`, `VITE_SUPABASE_URL`, and `VITE_SUPABASE_PUBLISHABLE_KEY`
in `frontend/.env.local` before starting Vite.

App available at `http://localhost:5173`.

## Testing

```bash
# Backend — 139 tests (unit + integration with Testcontainers)
cd backend && dotnet test --collect:"XPlat Code Coverage"

# Frontend — 138 tests
cd frontend && npm run test:coverage
```

Coverage target: **80%+** on both backend and frontend. Generated code, EF migrations,
and the external Anthropic SDK boundary are excluded from the target.

## Project Status

Built sprint by sprint and completed through the following milestones:

- ✅ Sprint 0-1 — Backend/frontend scaffold, MVP chat flow
- ✅ Sprint 2 — SSE streaming, conversation CRUD, image upload, toasts, animations
- ✅ Sprint 3 — Redis cache-aside with graceful fallback
- ✅ Sprint 4 — Test coverage 80%+, CI, this README

## License

This project is proprietary — see [`LICENSE.md`](LICENSE.md). The source is public for
portfolio/review purposes only; no use, copy, modification, or redistribution is
permitted without written permission from the author.
