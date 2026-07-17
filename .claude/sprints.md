# Sprints Overview

## Sprint 0 Setup Backend

Duração: 2 a 3 horas

Objectivo: Repositório scaffolded, backend a correr localmente, PostgreSQL com migration inicial e seed user, health check funcional.

Entrega:
Solution .NET em backend/ com Clean Architecture (Domain, Application, Infrastructure, WebApi, Tests).
PostgreSQL via Docker Compose.
Migration inicial com tabelas users, conversations, messages e seed de 1 utilizador fixo.
GET /health confirma API e ligação à base de dados.
CORS configurado para futuro frontend (localhost:5173).

Backend tasks:
Verificar .NET 10 SDK e instalar dotnet-ef global tool.
Criar backend/Chatbot.slnx e projetos C# com referências correctas (secção 3+ da Fase B).
Instalar NuGet packages Sprint 0/1 (EF Core, Npgsql, Serilog).
docker-compose.yml com PostgreSQL 15.
ChatbotDbContext + entidades User, Conversation, Message.
Migration InitialCreate com seed user (UUID fixo em config).
Program.cs com DI base, CORS, Serilog, health endpoint.
backend/.env ou User Secrets para connection string (ANTHROPIC_API_KEY só necessária no Sprint 1).

Frontend tasks:
Adiado — iniciar após Sprint 0 backend concluído.

Sucesso:
dotnet build sem erros.
docker compose up — PostgreSQL acessível.
dotnet ef database update — tabelas criadas, user seed presente.
GET /health retorna 200 com estado da BD.

Dependências:
.NET 10 SDK. dotnet-ef global tool. Docker Desktop. Documentação em docs/sprint_concluidos/.

Guia passo a passo: docs/sprint_concluidos/sprint-0-overview.md

## Sprint 1 MVP Core

Duração: 1 semana, 4 a 6 horas

Objectivo: Chat funcional com persistência em PostgreSQL

Entrega:
Criar conversation. Enviar mensagem. Claude responde. Mensagens persistem. Histórico carrega. Listar conversas.

Backend tasks:
Estrutura Clean Architecture com Domain, Application, Infrastructure, WebApi
Entity Framework Core com PostgreSQL
Entities: Conversation, Message
Repositories: ConversationRepository, MessageRepository
Use cases: CreateConversationUseCase, SendMessageUseCase
AnthropicService para chamar Claude API
Endpoints: POST /conversations, GET /conversations, GET /conversations/{id}/messages, POST /conversations/{id}/messages
Fluent Validation básica

Frontend tasks:
Chat UI com input e message list
Conversation sidebar
Zustand store para state
Axios para HTTP client
Carregamento de conversation anterior

Sucesso:
Enviar mensagem funciona. Claude responde. Database persiste. Histórico mantém-se entre recargas.

Dependências:
.NET 10 SDK. Node.js 20.19+. PostgreSQL. Anthropic API key.

## Sprint 2 UX e Imagens

Duração: 1 semana, 5 a 7 horas

Objectivo: Streaming, imagens e experiência melhorada

### Sprint 2.1 Streaming SSE — CONCLUÍDO (14 jul 2026)

Entrega:
Streaming SSE end-to-end. Resposta do Claude token-a-token. Persistência antecipada da mensagem do user. Erros traduzidos no frontend. Testes backend + frontend. Smoke test manual na UI confirmado.

Concluído:

- Backend: `StreamClaudeAsync`, `StreamEvent`, `PrepareAsync` + `StreamAssistantReplyAsync`, endpoint SSE nativo .NET 10
- Frontend: `sendMessageStream`, store com mensagens otimistas e crescimento incremental
- `dotnet test` + `npm run test` (72/72) a passar

Sessão: `.claude/memory/Sessions/2026-07-14-sprint2-streaming-sse-completed.md`

### Sprint 2 restante — Concluído (21 jul 2026)

Entrega:
Upload e processamento de imagens. Animations. Conversation management (delete, rename). Toast notifications.

Backend tasks:
Image upload com FormData
Image validation (formato, tamanho)
PATCH /conversations/{id} para rename
DELETE /conversations/{id} para delete com cascade
Logging estruturado

Frontend tasks:
Image upload input
Motion animations para fade in/out mensagens
Loading skeletons
Toast notifications para erros
Delete/rename conversation UI

Sucesso (quando completo):
Imagens carregam. Claude descreve imagens. Animations suaves. Delete funciona. Rename funciona.

Dependências:
Sprint 2.1 completo. Motion library.

## Sprint 3 Performance e Cache

Duração: 1 semana, 4 a 6 horas

Objectivo: Otimizar com Redis e validar performance

Entrega:
Cache de histórico com Redis. Rate limiting. Logs estruturados. Chunking de contexto longo. Preparação para job queue.

Backend tasks:
Redis com Upstash
Cache strategy para mensagens recentes
Rate limiting middleware
Serilog para logs estruturados
Chunking logic para histórico grande
Performance monitoring com timing
Query optimization

Frontend tasks:
Sem mudanças significativas
Performance profiling

Sucesso:
Segunda mensagem carrega de cache. Rate limit retorna 429. Logs estruturados. Histórico grande não causa timeout.

Dependências:
Sprint 2 completo. Upstash account. Conhecimento de Redis.

## Sprint 4 Produção

Duração: 1 semana, 3 a 5 horas

Objectivo: Production-ready com testes e documentação

Entrega:
Unit tests 80% coverage. Integration tests. Swagger docs. Security audit. Performance validated. Deployment checklist.

Backend tasks:
Unit tests para use cases críticos com xUnit
Integration tests com WebApplicationFactory
Swagger com XML comments
Security audit (env vars, validação, CORS, secrets)
Performance testing
Docker multi-stage build
Database migrations validadas

Frontend tasks:
Production build otimizado
Bundle size analysis
Tree shaking verificado

Documentation:
README com setup
API docs completos
Architecture decision registry atualizado
Troubleshooting guide

Sucesso:
Tests passam. Coverage 80%+. Swagger acessível. Docker builds sem erros. Security audit passed. Documentação completa. Deploy em Render testado.

Dependências:
Sprints 1 a 3 completos. xUnit instalado. Swagger NuGet instalado.

## Total Project

Sprint 0 (setup backend) + 4 sprints de 1 semana cada
18 a 27 horas totais
Incremento funcional por sprint
Cada sprint independente após anterior completo
Documentação actualiza com cada sprint
Code review obrigatório antes de conclusão

Sprint 0 prepara fundações. Sprint 1 é crítico — define arquitetura que Sprint 2 e 3 apenas expandem. Sprint 4 valida tudo.
