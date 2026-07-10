---
name: gotcha-anthropic-sdk-shape
description: A forma real do SDK oficial Anthropic (pacote NuGet Anthropic 12.x) diverge do pseudocódigo genérico assumido em 04-anthropic-service.md
metadata:
  type: project
---

Ao implementar `AnthropicService` no Sprint 1, o pseudocódigo em `docs/sprints/sprint1/04-anthropic-service.md` assumiu uma forma de SDK genérica (construtor `new AnthropicClient(apiKey)`, tipo `Anthropic.Message` com `Role`/`Content` como string, método `CreateAsync(model:, maxTokens:, messages:)`, resposta com `.Content[i].Type`/`.Text` planos). A API real do pacote `Anthropic` 12.35.1 é bastante diferente:

- Construtor: `new AnthropicClient(new ClientOptions { ApiKey = ... })` — `ClientOptions` vive em `Anthropic.Core`, `AnthropicClient` no namespace raiz `Anthropic`.
- Mensagens de request: `Anthropic.Models.Messages.MessageParam` (não `Message`), com `Role` como enum (`Role.User`/`Role.Assistant`, não string) e `Content` aceitando `string` diretamente.
- Chamada: `MessageCreateParams { Model, MaxTokens, Messages }` passado como objeto único a `client.Messages.Create(parameters, cancellationToken)` — não `CreateAsync` com parâmetros soltos.
- Resposta: `response.Content` é `IReadOnlyList<ContentBlock>`, um discriminated union sem `.Type`/`.Text` — extrai-se com `.TryPickText(out var block)` ou `.Match(text => ..., thinking => ..., ...)` (12 variantes de bloco).
- Colisão de nomes: `Anthropic.Models.Messages.Message` (tipo de resposta do SDK) colide com `Domain.Entities.Message` (entidade do projeto) — `CS0104` ambíguo se ambos os namespaces estiverem em `using` no mesmo ficheiro. Resolvido com alias: `using DomainMessage = Domain.Entities.Message;`.

**Why:** SDKs de IA tendem a usar builders/options objects e discriminated unions para respostas polimórficas (bloco de texto vs. tool use vs. thinking), não assinaturas simples de parâmetros soltos. Sem confirmar a `.xml` doc do pacote instalado (`~/.nuget/packages/anthropic/{versão}/lib/{tfm}/Anthropic.xml`) ou o `README.md` do pacote, é fácil assumir a forma errada.

**How to apply:** Antes de escrever pseudocódigo de integração com qualquer SDK externo (não só Anthropic), verificar a assinatura real no `.xml`/README do pacote já instalado em vez de extrapolar de outros SDKs conhecidos. Ao rever código que integra este SDK, confirmar sempre: `ClientOptions` para credenciais, `MessageParam`/`MessageCreateParams` como objetos (não parâmetros soltos), `Content` como union type com `TryPickText`/`Match`, e alias de namespace para `Message` se `Domain.Entities.Message` estiver no mesmo ficheiro. Relacionado: [[feedback_record_vs_class_constructor]] (mesma categoria de erro — assumir forma de API por analogia em vez de confirmar).
