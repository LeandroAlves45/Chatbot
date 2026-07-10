---
name: gotcha-efcore-client-generated-guid-concurrency
description: EF Core lança DbUpdateConcurrencyException (0 rows affected) ao inserir entidades novas com Guid gerado no domínio e adicionadas via propriedade de navegação já rastreada
metadata:
  type: project
---

Ao implementar `SendMessageUseCase` no Sprint 1, `POST /conversations/{id}/messages` devolvia `500` com `DbUpdateConcurrencyException: expected to affect 1 row(s), but actually affected 0 row(s)` no `SaveChangesAsync`, mesmo com a tabela `Messages` vazia (confirmado via `psql` — não era conflito real de dados).

Causa: `Conversation.Id` e `Message.Id` são `Guid` gerados no domínio (`Guid.NewGuid()` em `Conversation.AddMessage()` e em `CreateConversationUseCase`), nunca pela BD. Sem `ValueGeneratedNever()` explícito na configuração EF Core (`ChatbotDbContext.OnModelCreating`), o EF pode ficar ambíguo sobre se um Guid já preenchido significa "entidade já existe" (→ tenta `UPDATE`) ou "entidade nova com PK client-generated" (→ devia fazer `INSERT`). O problema agravava-se por `Message` ser adicionada via `conversation.Messages.Add(message)` (propriedade de navegação de uma `Conversation` já rastreada com `.Include(Messages)`), não diretamente via `_context.Messages.Add(...)`.

**Why:** É um cenário documentado da Microsoft para PKs `Guid`/`uuid` sem `IDENTITY`/`SERIAL` na BD — comum em Postgres com EF Core, porque ao contrário de `int` auto-increment, o EF não tem heurística óbvia de "valor default = ainda não existe" para Guid (o default de Guid, `Guid.Empty`, raramente é usado como sentinela).

**How to apply:** Sempre que uma entidade tiver PK `Guid` gerada em C# (não pela BD), configurar explicitamente no `OnModelCreating`:
```csharp
modelBuilder.Entity<T>().Property(e => e.Id).ValueGeneratedNever();
```
Isto é só metadata do EF (não gera SQL — a migration correspondente fica vazia, confirmado). Aplicar a **todas** as entidades com este padrão, não só à que falhou primeiro — neste projeto, tanto `Conversation` como `Message` precisaram da correção. Ver [[gotcha_anthropic_sdk_shape]] para outro caso da mesma sessão onde a causa raiz exigiu inspecionar comportamento real em vez de assumir pelo pseudocódigo.
