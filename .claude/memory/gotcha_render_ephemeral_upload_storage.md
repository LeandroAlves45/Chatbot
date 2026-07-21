# Gotcha — uploads locais não persistem no Render

## Contexto

O Sprint 2.2 usa `LocalImageStorageService` para guardar anexos em
`backend/WebApi/wwwroot/uploads` e servi-los com `UseStaticFiles()`.

## Limitação

O filesystem dos Web Services do Render é efémero. Os ficheiros locais podem
desaparecer após deploy, restart, substituição da instância ou spin-down.
Consequentemente, o storage local é adequado apenas para desenvolvimento e
testes do MVP; não constitui armazenamento persistente de produção.

## Decisão

- Manter `LocalImageStorageService` durante o desenvolvimento do Sprint 2.2.
- Não considerar uploads locais como dados persistentes em produção.
- Antes de disponibilizar uploads em produção, substituir a implementação de
  `IImageStorageService` por object storage, mantendo o contrato do Domain.
- Opções adequadas incluem Cloudflare R2, Amazon S3, Azure Blob Storage ou outro
  serviço compatível com o modelo de deployment escolhido.
- Um persistent disk do Render só deve ser escolhido se as limitações de
  mounting, escalabilidade e disponibilidade forem aceitáveis para a aplicação.
- Decisão tomada em 21 jul 2026: substituir por Supabase Storage privado, conforme plano
  documentado em [[project_codex_hardening_plan]] (doc 02 do Codex).

## Critério de produção

Um upload só está pronto para produção quando:

1. sobrevive a deploys e restarts;
2. não depende do disco efémero da instância;
3. possui limites de tamanho e validação de formato no backend;
4. utiliza nomes gerados pelo servidor;
5. tem uma política definida de remoção e retenção.
