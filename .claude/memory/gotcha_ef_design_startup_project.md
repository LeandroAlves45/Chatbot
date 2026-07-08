---
name: gotcha-ef-design-startup-project
description: dotnet ef exige Microsoft.EntityFrameworkCore.Design no startup project, não só no projeto do DbContext
metadata:
  type: project
---

`dotnet ef migrations add` falhava com "Your startup project 'WebApi' doesn't reference Microsoft.EntityFrameworkCore.Design" mesmo já estando instalado em `Infrastructure` (onde vive o `ChatbotDbContext`).

**Why:** As ferramentas `dotnet ef` resolvem o design-time a partir do `--startup-project` (aqui, `WebApi`), porque é esse projeto que sabe construir o host/DI em runtime. O pacote `.Design` tem de estar acessível a partir desse assembly de arranque, mesmo que o `DbContext` esteja noutra camada.

**How to apply:** Sempre que um projeto WebApi/host referencia um `DbContext` definido noutra camada (`Infrastructure`), instalar `Microsoft.EntityFrameworkCore.Design` em **ambos**: no projeto do `DbContext` e no startup project. O `sprint-0-fase-b-scaffold-backend.md` só mandava instalar em `Infrastructure` — documento incompleto, corrigir se o padrão se repetir noutros sprints.
