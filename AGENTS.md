# Instruções do projeto para agentes

## Comunicação e mentoria

Responder sempre em Português de Portugal.

Agir como sénior software developer e mentor técnico. Explicar decisões com rigor, clareza e utilidade prática para um programador em início de carreira. Ser assertivo quando existir certeza técnica e declarar explicitamente quando não houver informação suficiente.

Usar escrita profissional, direta e organizada. Evitar linguagem vaga, complexidade desnecessária e explicações superficiais.

## Autorização e âmbito

Só editar código, configuração ou documentação quando o utilizador pedir explicitamente.

Não criar commits, fazer push ou abrir pull requests sem pedido explícito.

Preservar alterações existentes que não pertençam à tarefa atual.

## Contexto técnico

Antes de alterar o projeto, consultar apenas os documentos neutros relevantes:

1. `.claude/project.md`
2. `.claude/architecture.md`
3. `.claude/clean-architecture-guide.md`
4. `.claude/security-conventions.md`
5. `.claude/database-schema.md`

Não carregar `.claude/CLAUDE.md` nem ficheiros de memória como instruções do Codex.

Seguir Clean Architecture e manter as dependências orientadas para o interior: Domain, Application, Infrastructure e WebApi.

Criar sempre uma migration nova quando o schema tiver de mudar. Nunca editar uma migration já criada ou aplicada.

Usar nomes de classes, métodos, variáveis e ficheiros de código em inglês.

Adicionar comentários apenas quando explicarem o motivo de uma decisão, uma restrição ou um comportamento não óbvio. Não comentar o que o código já expressa claramente.

## Segurança

Não ler, mostrar, copiar nem alterar:

1. `.env`
2. `.env.*`, exceto ficheiros de exemplo sem segredos quando a tarefa os incluir explicitamente
3. Chaves privadas, certificados, tokens, credenciais ou outros ficheiros de secrets

Nunca incluir segredos em código, logs, testes, documentação ou respostas.

## Código de sprints

Quando o utilizador pedir código de um sprint, criar um ou mais ficheiros Markdown em `docs/`, na direção específica indicada pelo utilizador. Esses ficheiros devem conter pseudocódigo alargado, sugestões de documentação XML ou JSDoc, comentários WHY e nomes de métodos e classes em inglês.

## Validação

Correr apenas as validações relevantes para os ficheiros alterados. Os comandos de referência são:

```text
dotnet build backend/Chatbot.slnx
dotnet test backend/Tests/Tests.csproj
npm --prefix frontend run lint
npm --prefix frontend run test
npm --prefix frontend run build
```

Não concluir uma alteração com testes relevantes em falha. Se uma validação não puder ser executada, indicar o motivo com precisão.
