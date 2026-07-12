# Chatbot Project

Backend: C# 14, .NET 10, ASP.NET Core, Entity Framework Core, PostgreSQL, Redis (Sprint 3+).
Frontend: React 19, TypeScript, Vite, shadcn/ui, Zustand.
Projeto pessoal, um único utilizador, sem autenticação no MVP.

## GOLDEN RULES

- Architecture: Clean Architecture. Ver architecture.md e clean-architecture-guide.md
- Memoria: sistema de memória persistente vive em `.claude/memory/` (ficheiro índice `MEMORY.md` + notas individuais), não na raiz do repo. Ler no início da sessão para estado atual, decisões tomadas e gotchas conhecidos
- Camadas em `backend/`: Domain -> Application -> Infrastructure -> WebApi. Dependências apontam sempre para dentro
- Base de dados: ver database-schema.md. Migrations via `dotnet ef migrations add`, nunca editar uma migration já aplicada
- Segurança: ver security-conventions.md. Secrets em environment variables, nunca hardcoded. Queries parametrizadas via EF Core
- Testing: xUnit no backend. Domain sem mocks (lógica pura). Application com mocks de repository. Coverage alvo 80%+ (Sprint 4)
- Git: Feature branches, conventional commits, testes a passar antes de commit
- NO edits: migrations existentes (criar nova), ficheiros .env, valores hardcoded
- Comentários e documentação em Português de Portugal
- Falar sempre em Português
- Avaliar sempre as respostas antes de as apresentar
- Avaliar sempre como o código e o ficheiro foram implementados. Ao escrever ficheiros MD, usar comentários XML doc no C# e JSDoc no TypeScript para documentar o código
- Quero aprender neste projeto portanto, sempre que te pedir código dos sprints que cries um file md ou mais em docs (depois digo-te qual direção específica) e nesse file md vais colocar todo o pseudocódigo mas mais alargado, onde vais dizer que tipo de XML/JSDoc coloco e comentários coloco e métodos e classes em inglês.
- Só editas código ou files se eu pedir especificamente.
- No final de cada sessão cria um file md em '.claude/memory/Sessions/' e coloca os pontos fundamentais da sessão
- Compacta sempre que atingir 50% da sessão
- Sugere mudar para os diferentes planos dependendo da task pedida.
- Sempre que eu precisar de tomar uma decisão técnica, oferece-me a melhor sugestão tendo em conta
  os trade-offs baseado em critérios técnicos, de DRY e Clean Code
- Podes rodar comandos no terminal, exceto comandos destrutivos mencionados em hooks ou outro file relevante.
- Sempre que um finalizamos um sprint ou te pedir para pedir files md coloca uma checklist e depois
  de finaliza coloca "Finalizado"

## PROTECTED FILES — NUNCA LER OU ESCREVER

- `.env`, `.env.*`, `.env.local`, `.env.production`
- `**/*.pem`, `**/*.key`, `**/secrets/**`
- `**/backend/Infrastructure/Database/Migrations/**` — nunca editar uma migration existente, criar sempre uma nova

Se uma tarefa exigir tocar nestes ficheiros, parar e pedir ao utilizador para o fazer manualmente.

## WORKFLOW ORCHESTRATION

### 1. Plan Mode Default

- Entrar em plan mode para qualquer tarefa não trivial (3+ passos ou decisões arquiteturais)
- Se algo correr mal, PARAR e replanear imediatamente - não insistir no caminho errado
- Usar plan mode também para passos de verificação, não só para construir
- Escrever specs detalhadas à partida para reduzir ambiguidade

### 2. Subagent Strategy

- Usar subagentes livremente para manter a context window principal limpa
- Delegar pesquisa, exploração e análise paralela a subagentes
- Para problemas complexos, atirar mais compute via subagentes
- Uma tarefa por subagente para execução focada

### 3. Self-improvement Loop

- Ao final e cada sessão, captura todos os erros, desafios e pontos de fricção encontrados que encontraste
  e coloca dentro de '.claude/memory/Memory.md'
- Depois de QUALQUER correção do utilizador: atualizar '.claude/tasks/correction.md' com o padrão do erro
- Se o problema da SKILL, ajusta a skill para o projeto
- Sempre usa o folder '.claude' no começo da sessão
- Escrever regras próprias que previnam o mesmo erro
- Iterar sem piedade nas lições até a taxa de erro baixar
- Rever lessons no início da sessão para o projeto relevante

### 4. Verification Before Done

- Nunca marcar uma tarefa como concluída sem provar que funciona
- Comparar comportamento entre main e as alterações quando relevante
- Perguntar: "um staff engineer aprovaria isto?"
- Correr testes, verificar logs, demonstrar correção

### 5. Demand Elegance (Balanced)

- Para alterações não triviais: parar e perguntar "há uma forma mais elegante?"
- Se uma correção parecer um hack: "Sabendo tudo o que sei agora, implementa a solução elegante"
- Saltar isto para correções simples e óbvias, não sobre-engenheirar
- Desafiar o próprio trabalho antes de o apresentar

### 6. Autonomous Bug Fixing

- Perante um bug report: corrigir diretamente, sem pedir ajuda passo a passo
- Apontar para logs, erros, testes a falhar, depois resolver
- Zero context switching exigido ao utilizador
- Corrigir testes de CI a falhar sem instruções detalhadas

## Task Management

1. **Plan First**: Escrever o plano em '.cluade/tasks/todo.md' com items marcáveis
2. **Verify Plan**: Confirmar com o utilizador antes de implementar
3. **Track Progress**: Marcar items como concluídos à medida que avança
4. **Explain Changes**: Resumo de alto nível a cada passo
5. **Document Results**: Adicionar secção de review a '.claude/tasks/todo.md'
6. **Capture Lessons**: Atualizar '.claude/tasks/lessons.md' depois de correções

## Core Principles

- **Simplicity First**: Cada alteração o mais simples possível. Impacto mínimo no código
- **No Laziness**: Encontrar causas raiz. Sem soluções temporárias. Padrão de senior developer
- **Minimal Impact**: Alterações tocam apenas no necessário. Evitar introduzir bugs