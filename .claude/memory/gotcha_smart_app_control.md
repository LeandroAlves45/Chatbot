---
name: gotcha-smart-app-control
description: Windows Smart App Control bloqueava dotnet ef ao carregar DLLs locais não assinadas — resolvido desactivando SAC
metadata:
  type: project
---

`dotnet ef database update` falhava com "Could not load assembly 'Infrastructure'. Ensure it is referenced by the startup project" mesmo com a referência de projecto correcta em `WebApi.csproj`. O erro genérico escondia a causa real.

Investigação com `Get-WinEvent -LogName Microsoft-Windows-CodeIntegrity/Operational` revelou a causa: **Smart App Control (SAC)** do Windows 11 estava a bloquear `Infrastructure.dll` por não ter assinatura digital nem reputação estabelecida — "did not meet the Enterprise signing level requirements". Isto acontece com qualquer DLL compilada localmente via `dotnet build`, não é específico deste projecto.

**Why:** SAC é desenhado para PCs de utilizador final (bloqueia malware desconhecido/não assinado), não para máquinas de desenvolvimento onde se compila código local constantemente. A própria Microsoft recomenda desactivá-lo em ambientes de dev.

**How to apply:** Resolvido desactivando SAC em Definições do Windows → Privacidade e segurança → Segurança do Windows → Controlo de aplicações e browsers → Controlo Inteligente de Aplicações → Desativado. **Requer reiniciar o Windows** para ter efeito — só desactivar não chega. Nota: desactivar é irreversível sem reset completo do Windows (aviso da própria Microsoft). Se este erro reaparecer noutra máquina ou após reinstalação do Windows, verificar SAC primeiro antes de investigar referências de projecto/build.
