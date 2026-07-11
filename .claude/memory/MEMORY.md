# Memory Index

## Estado Atual

Sprint 0 concluído. Sprint 1 (MVP Core, backend) com os 4 endpoints implementados e testados manualmente via Swagger UI: `POST /api/conversations`, `GET /api/conversations`, `GET /api/conversations/{id}/messages`, `POST /api/conversations/{id}/messages` — este último já confirmado com resposta real do Claude e persistência em PostgreSQL. Swagger UI (Swashbuckle) instalado e ligado só em Development. Build da solution completa a passar (0 erros, 0 warnings) em 2026-07-10.

## Próximos Passos (após finalizar testes manuais do Sprint 1)

1. Corrigir `ImageUrl` de `string.Empty` para `null` em `SendMessageUseCase.cs:60` (mensagens do assistente nunca têm imagem — inconsistência semântica sinalizada em code review de 2026-07-10, já foi aplicada).
2. Correr os testes automatizados do ficheiro `docs/sprints/sprint1/08-testing-checklist.md` (`dotnet test`) — ainda não confirmado nesta sessão se foram escritos/correm. (Ficou concluido)
3. Completar o smoke test manual completo do `docs/sprints/sprint1/09-smoke-test-sprint1.md` (falta: prova de persistência após reiniciar a API, teste de conversa inexistente devolve 404). (Ficou concluido)
4. Decidir se `local@chatbot.com` (seed) fica como está ou se alinha com `local@chatbot.dev` mencionado no doc do Sprint 0 (não bloqueante, só inconsistência de documentação). (Ficou decidido)
5. Planear o sprint seguinte: frontend (Chat UI React) ainda não foi iniciado — pasta `frontend/` continua vazia. (Próximo passo.)

## Gotchas / Notas Importantes

- [OpenApi vulnerability sem correção possível](gotcha_openapi_vulnerability.md) — Microsoft.OpenApi 2.0.0 (NU1903) preso por breaking change no source generator do AspNetCore.OpenApi
- [EF Design precisa estar no startup project](gotcha_ef_design_startup_project.md) — dotnet ef falha se Microsoft.EntityFrameworkCore.Design só estiver em Infrastructure, tem de estar também em WebApi
- [Smart App Control bloqueava dotnet ef](gotcha_smart_app_control.md) — Windows 11 SAC bloqueava DLLs locais não assinadas; resolvido desactivando SAC + reboot
- [Forma real do SDK Anthropic diverge do pseudocódigo](gotcha_anthropic_sdk_shape.md) — ClientOptions, MessageParam/MessageCreateParams como objetos, ContentBlock como union type, colisão de nome Message com Domain.Entities.Message
- [EF Core + Guid client-generated causa DbUpdateConcurrencyException](gotcha_efcore_client_generated_guid_concurrency.md) — PKs Guid geradas em C# (não pela BD) precisam de `ValueGeneratedNever()` explícito, senão EF pode tentar UPDATE em vez de INSERT em entidades novas adicionadas via navegação
