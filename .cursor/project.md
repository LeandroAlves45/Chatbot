# Project Claude Personal Assistant

## What Is This

Claude Personal Assistant é uma aplicação web que funciona como interface pessoal para Claude API. Permite conversar com Claude, manter histórico persistente de conversas, carregar imagens que Claude processa e gerenciar múltiplas conversas em paralelo.

O projeto existe para aprendizagem estruturada em Clean Architecture, integração com APIs externas, persistência em base de dados relacional, caching com Redis e deployment production-grade em infraestrutura gratuita.

## What It Does

Frontend React permite utilizador enviar mensagens de texto e imagens. Backend ASP.NET Core valida input, chama Claude API com histórico acumulado, persiste mensagens em PostgreSQL. Respostas de Claude aparecem em streaming tempo real. Utilizador vê histórico completo de conversas anteriores.

Sistema é pessoal (um utilizador). Não há autenticação. Correr localmente e em produção.

## Objective

Construir demonstração prática de software moderno: arquitetura robusta, padrões profissionais, integração confiável com APIs, persistência segura de dados, deployment em produção.

Aprender Clean Architecture implementando versão real. Entender camadas Domain, Application, Infrastructure, WebApi. Compreender separação de responsabilidades, inversão de dependência, testabilidade.

## Tech Stack

Backend: C# 14, .NET 10 LTS, ASP.NET Core 10, Entity Framework Core 10, PostgreSQL 15, Redis, Anthropic SDK

Frontend: React 19.2.3, TypeScript 5.8, Vite 8, shadcn/ui v4, Motion v12, Zustand 5.0.14

Deployment: Docker multi-stage, Render para backend, Vercel para frontend, Neon para PostgreSQL, Upstash para Redis

Development: .NET 10 SDK, dotnet-ef global tool, Node.js 20.19+ (frontend, Sprint 1+), PostgreSQL ou Docker, Git

## Project Structure

backend/Domain: Entities, interfaces de negócio puro
backend/Application: Use cases, DTOs, serviços de aplicação
backend/Infrastructure: Repositories, EF Core, serviços externos
backend/WebApi: Minimal APIs, middleware, Dependency Injection
backend/Tests: Unit tests, integration tests

Frontend (futuro): frontend/src/components, stores, services, types

## Commands To Run

Backend setup
cd backend
dotnet restore
dotnet ef database update --project Infrastructure --startup-project WebApi
dotnet run --project WebApi

Resultado: Backend em http://localhost:5000

Frontend setup
npm install
npm run dev

Resultado: Frontend em http://localhost:5173

Database migrations
dotnet ef migrations add NomeMigration --project backend/Infrastructure --startup-project backend/WebApi
dotnet ef database update --project backend/Infrastructure --startup-project backend/WebApi

Backend tests
dotnet test

Frontend tests
npm run test

Docker build
docker build -t chatbot-backend:latest .

Production deployment
git push origin main

Automático em Render (backend) e Vercel (frontend)

## Dependencies

Backend dependencies (NuGet)
Microsoft.EntityFrameworkCore 10.0.0
Microsoft.EntityFrameworkCore.Design 10.0.0
Npgsql.EntityFrameworkCore.PostgreSQL 10.0.0
Anthropic 10+ (SDK oficial NuGet — dotnet add package Anthropic)
FluentValidation.DependencyInjectionExtensions 11.x
StackExchange.Redis 2.7.0 (Sprint 3)
Serilog.AspNetCore 8.x

Frontend dependencies (npm)
react 19.2.3
react-dom 19.2.3
typescript 5.8
vite 8.0.0
@vitejs/plugin-react 6.0.0
shadcn-ui latest
framer-motion renomeado para motion 12.0.0
zustand 5.0.14
axios 1.6.0
tailwindcss latest (v4 — requerido por shadcn/ui v4)
@tailwindcss/vite latest (plugin Vite para Tailwind v4)

Development dependencies (npm)
@types/react 19.0.0
@types/react-dom 19.0.0
vite latest
typescript latest

Development dependencies (NuGet)
dotnet-ef global tool (dotnet tool install --global dotnet-ef)
xUnit 2.6.0
Moq 4.20.0
Microsoft.EntityFrameworkCore.InMemory 10.0.0

## Environment Variables

Backend (.env ou Render settings)
ASPNETCORE_ENVIRONMENT=Development ou Production
ASPNETCORE_URLS=http://localhost:5000
ConnectionStrings__DefaultConnection=postgresql://usuario:password@localhost:5432/chatbot_dev
ANTHROPIC_API_KEY=sk-ant-xxxxx
REDIS_CONNECTION_STRING=localhost:6379 (Sprint 3)

Frontend (.env.local ou Vercel)
VITE_API_URL=http://localhost:5000

Nunca commitr .env files. Adicionar em .gitignore.

## Installation Summary

Clone repository
git clone <url>
cd Chatbot/backend
dotnet restore

cd ../frontend
npm install

Configure backend/.env (copiar de .env.example)

Rodar backend
cd backend
dotnet run --project WebApi

Rodar frontend
cd Chatbot.Frontend
npm run dev

Aceder em http://localhost:5173

## Database Setup

PostgreSQL local com Docker
docker run -d --name postgres-chatbot -e POSTGRES_PASSWORD=password -e POSTGRES_DB=chatbot_dev -p 5432:5432 postgres:15

Ou usar PostgreSQL instalado localmente

Migrations
dotnet ef database update

Verificar conexão
psql -h localhost -U postgres -d chatbot_dev

## Key Points

Projeto é pessoal, não multi-utilizador
API Key da Anthropic em environment variables, nunca em código
PostgreSQL é único banco dados persistente
Redis adiciona-se em Sprint 3
Docker para containerização
Deploy automático via git push
Sem autenticação neste MVP
Suporte apenas a utilizador local
