# Dev.Time.Tracker

Calculadora de **horas de experiência** no calendário real (feriados, férias, afastamentos) **e** RPG de carreira para empresa de tecnologia: herói, servidor (empresa), guilds, parties, quests, dashboard, fórum, eventos e integrações (webhook / API key).

Documentação completa: **[docs/](docs/)**.

Requer **.NET SDK 10** (`global.json`: 10.0.400).

## Executar

```bash
dotnet test Dev.Time.Tracker.slnx
dotnet run --project src/Dev.Time.Tracker.Api
cd src/Dev.Time.Tracker.Web && npm install && npm run dev
dotnet run --project src/Dev.Time.Tracker.Cli -- --json samples/example-sao-paulo.json
dotnet run --project src/Dev.Time.Tracker.Cli -- --played-hours 2500
```

No VS Code, compound **API + Web**. Na rede local (celulares), **API + Web (LAN :80)**.

| Superfície | Endereço |
|---|---|
| UI | http://localhost:5173 — `/` calculadora, `/hero`, `/party`, `/dashboard` |
| API | http://localhost:5230 |
| OpenAPI | http://localhost:5230/openapi/v1.json |
| CLI | `dotnet run --project src/Dev.Time.Tracker.Cli -- --help` |
| HTTP | pasta `requests/` |

Login de desenvolvimento: ficha em `/hero` (`POST /api/auth/dev-login`). Com `DATABASE_URL` usa Neon; senão, com `Database:Provider=InMemory`, store em memória.

## Arquitetura (resumo)

```
src/Dev.Time.Tracker.Web             SPA React (Vite)
src/Dev.Time.Tracker.Api             endpoints
src/Dev.Time.Tracker.Cli             horas / ranking em texto
src/Dev.Time.Tracker.Application     casos de uso
src/Dev.Time.Tracker.Domain          regras
src/Dev.Time.Tracker.Infrastructure
tests/Dev.Time.Tracker.UnitTests
docs/
```

Node pinado em `src/Dev.Time.Tracker.Web/.nvmrc`. Detalhes de horas, ranking e LAN: [docs/calculator.md](docs/calculator.md) e [docs/getting-started.md](docs/getting-started.md).
