# Memory Index

## Estado Atual

Sprint 0 — Fase C (Base de Dados) concluída: migration InitialCreate aplicada, tabelas Users/Conversations/Messages criadas, seed do utilizador único confirmado na BD. Próximo: Fase D (API e Health Check).

## Gotchas / Notas Importantes

- [OpenApi vulnerability sem correção possível](gotcha_openapi_vulnerability.md) — Microsoft.OpenApi 2.0.0 (NU1903) preso por breaking change no source generator do AspNetCore.OpenApi
- [EF Design precisa estar no startup project](gotcha_ef_design_startup_project.md) — dotnet ef falha se Microsoft.EntityFrameworkCore.Design só estiver em Infrastructure, tem de estar também em WebApi
- [Smart App Control bloqueava dotnet ef](gotcha_smart_app_control.md) — Windows 11 SAC bloqueava DLLs locais não assinadas; resolvido desactivando SAC + reboot
