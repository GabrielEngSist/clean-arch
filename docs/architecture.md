# Arquitetura

Clean architecture: regras no Domain, casos de uso no Application (MediatR), HTTP fino na Api, SPA à parte.

```
src/Dev.Time.Tracker.Web             SPA React (Vite) — `/`, `/hero`, `/party`, `/dashboard`, `/s/:id`
src/Dev.Time.Tracker.Api            endpoints
src/Dev.Time.Tracker.Cli             relatório de horas/ranking
src/Dev.Time.Tracker.Contracts       DTOs da calculadora
src/Dev.Time.Tracker.Application     handlers (RPG, community, ingest, integrations)
src/Dev.Time.Tracker.Domain           calendário, ranking, heróis, mundo, community
src/Dev.Time.Tracker.Infrastructure    feriados, EF/Neon, store em memória, HMAC, sessão
tests/Dev.Time.Tracker.UnitTests
docs/                               esta documentação
samples/                            JSON da calculadora
requests/                           exemplos HTTP
```

Handlers relevantes:

- RPG: `EnsureHero`, ficha, mundo, ingestão de quest, horas-XP
- Integrações: criar / listar / revogar, lookup por prefixo + hash
- Community: dashboard, gatherings, fórum, social, certificados

## Persistência

| Modo | Quando | Dados |
|---|---|---|
| Neon / Npgsql | `DATABASE_URL` ou connection string preenchida | EF Core + `DatabaseInitializer` (`CREATE TABLE IF NOT EXISTS`, `ALTER` de colunas novas) |
| InMemory | `Database:Provider=InMemory` **e** sem `DATABASE_URL` | `InMemoryRpgStore` (singleton) |

`EnsureCreated` **não** altera banco já existente; o initializer aplica SQL idempotente (integrações, community, `IsModerator`, status de certificado).

## Auth e ingestão

- Sessão: cookie assinado (`Auth:SigningKey`)
- Webhook: SHA-256 da API key (`dtrk_`) ou HMAC do body
- OpenAPI gerado em runtime (`MapOpenApi`)

## Testes e CI

```bash
dotnet test tests/Dev.Time.Tracker.UnitTests/Dev.Time.Tracker.UnitTests.csproj
```

GitHub Actions: [`.github/workflows/ci.yml`](../.github/workflows/ci.yml) — `dotnet test` em Release no Ubuntu.

## Rede local

SPA responsiva. Mesmo Wi-Fi: API em `:5230` + `serve-lan.sh` (porta 80 ou 8080). `/api` no mesmo host, proxy para a API local.
