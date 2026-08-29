# Dev.Time.Tracker

Calcula **horas de experiência profissional** no calendário real (feriados, férias, afastamentos) e devolve um **título de ranking** a partir dessas horas. Variáveis omitidas não são inventadas.

Requer **.NET SDK 10** (`global.json`: 10.0.400).

## Executar

```bash
dotnet test Dev.Time.Tracker.slnx
dotnet run --project src/Dev.Time.Tracker.Api
cd src/Dev.Time.Tracker.Web && npm install && npm run dev
dotnet run --project src/Dev.Time.Tracker.Cli -- --json samples/example-sao-paulo.json
dotnet run --project src/Dev.Time.Tracker.Cli -- --played-hours 2500
```

No VS Code, use o compound **API + Web**. Na rede local (celulares), use **API + Web (LAN :80)**.

| Superfície | Endereço / comando |
|---|---|
| UI (React) | http://localhost:5173 |
| UI na LAN | http://MacBook-Air-de-Gabriel.local/ ou `:8080` se a 80 estiver ocupada |
| API | http://localhost:5230 |
| OpenAPI | http://localhost:5230/openapi/v1.json |
| CLI (ajuda) | `dotnet run --project src/Dev.Time.Tracker.Cli -- --help` |
| Exemplos HTTP | `requests/CalculateHours.http`, `requests/CalculateRanking.http` |

## API

| Método | Rota | Função |
|---|---|---|
| `GET` | `/api/health` | Health check |
| `POST` | `/api/calculate-hours` | Horas no calendário + ranking |
| `POST` | `/api/ranking` | Ranking a partir de `playedHours` |
| `GET` | `/api/ranking/curves?n=10` | Tabela `T(i)` para vários `p` |
| `POST` | `/api/shares` | Cria um id curto com os parâmetros |
| `GET` | `/api/shares/{id}` | Recupera os parâmetros do link curto |

`POST /api/calculate-hours` (campos omitidos entram como pendência, com a fórmula):

```json
{
  "startDate": "2020-01-15",
  "endDate": "2024-12-31",
  "location": "São Paulo, SP, Brasil",
  "dailyHours": 8,
  "weekdays": "seg, ter, qua, qui, sex",
  "productivityPercent": 70,
  "primaryActivityPercent": 80,
  "overtimeHours": 2,
  "overtimePeriodicity": "semana",
  "vacationDaysPerYear": 30,
  "vacationPeriods": [{ "start": "2023-01-02", "end": "2023-01-31", "reason": "férias" }],
  "leavePeriods": [{ "start": "2022-03-01", "end": "2022-03-15", "reason": "licença" }],
  "includeOptionalHolidays": true,
  "additionalHolidays": [{ "date": "2024-11-20", "name": "Municipal extra" }],
  "rankingN": 10,
  "rankingP": 2,
  "xpPerHour": 100
}
```

`location` pode ser substituído por `city`, `state` e `country`. Dias da semana aceitam `seg-sex`, `seg a sex` ou lista. Horas extras: `dia`, `semana`, `mes` (ou `day`, `week`, `month`).

`POST /api/ranking`:

```json
{ "playedHours": 2500, "xpPerHour": 100, "n": 10, "p": 2 }
```

## Horas

Percorre cada dia do intervalo inclusivo:

1. Dias corridos
2. Dias da jornada
3. Feriados nacionais em dia útil
4. Feriados estaduais e municipais do local
5. Férias (datas explícitas **ou** cota anual — não os dois)
6. Afastamentos
7. Horas normais
8. Horas extras (à parte)
9. Horas produtivas
10. Horas da atividade principal

Regras:

- Brasil: feriados nacionais oficiais (Páscoa Meeus; Consciência Negra a partir de 2024), 27 UFs e capitais/cidades grandes. Carnaval e Corpus Christi entram como facultativos (`incluirPontosFacultativos`, padrão `true`).
- Outros países: [Nager.Date](https://date.nager.at/).
- Município fora do catálogo: informe `feriadosAdicionais`.
- Cota de férias: ano civil completo recebe a cota inteira; ano parcial é proporcional. Sem datas, a cota vira dias da jornada (`cota × diasDaSemana / 7`).
- Extras: dia × dias trabalhados; semana × (trabalhados / dias da jornada); mês × fração real do mês.
- Produtivo e atividade principal aplicam-se em sequência sobre as horas brutas.

## Ranking

Iniciante → Novato → Amador → Hobby → Entusiasta → Dedicado → Fanático → Especialista → Prodígio → Campeão → Cérebro → Legend → Grão Mestre → Imortal

```
Hmax = N × 1000
T(i) = 0 se i=0; Hmax se i=13; senão Hmax × (i/13)^p
XP_total = horas × XP_por_hora
i = floor(13 × (XP_total / XP_Imortal)^(1/p))
```

Padrão: `N = 10`, `p = 2`, `XP/h = 100`. Sem arredondamento intermediário.

Usa horas da **atividade principal**, senão produtivas, senão brutas. Imortal cap: progresso 100% e XP excedente.

Exemplo oficial (2500 h): **Fanático**, 250 000 / 1 000 000 XP, ~48% no rank, 25% até Imortal, ~399 h até Especialista.

`p = 1` espaça os títulos de forma linear; `p > 1` deixa o começo barato e o Imortal caro. Limites por `p`: `GET /api/ranking/curves?n=10`.

## CLI

```
--start --end --location --daily-hours --weekdays
--productivity --primary-activity
--overtime --overtime-period day|week|month
--vacation-days-per-year --vacation-periods --leave-periods
--exclude-optional-holidays --json
--ranking-n --ranking-p --xp-per-hour --played-hours
```

Periods: `YYYY-MM-DD:YYYY-MM-DD:reason`, separated by `;`.

## Arquitetura

```
src/Dev.Time.Tracker.Web             SPA React (Vite) — tema LoL Math, query string e /s/{id}
src/Dev.Time.Tracker.Api             endpoints apenas
src/Dev.Time.Tracker.Cli             relatório em texto
src/Dev.Time.Tracker.Contracts       DTOs
src/Dev.Time.Tracker.Application     caso de uso (MediatR)
src/Dev.Time.Tracker.Domain          calendário, horas, ranking
src/Dev.Time.Tracker.Infrastructure  feriados (Brasil + Nager.Date) e links curtos
tests/Dev.Time.Tracker.UnitTests
samples/                             JSON de exemplo
```

A SPA sincroniza o formulário com a query string (`startDate`, `location`, `theme`, …). **Copiar link curto** grava os parâmetros em `POST /api/shares` e devolve um `/s/{id}` no origem atual.

Node 25 está pinado em `src/Dev.Time.Tracker.Web/.nvmrc`.

## Rede local (celular no mesmo Wi-Fi)

A UI é responsiva. No mesmo Wi-Fi:

1. Suba a API: `dotnet run --project src/Dev.Time.Tracker.Api`
2. Suba a SPA: `src/Dev.Time.Tracker.Web/serve-lan.sh`
3. No celular use o URL que o script imprimir.

O script tenta a porta 80 (`http://MacBook-Air-de-Gabriel.local/`). Se ela estiver ocupada — no seu Mac o **Rancher Desktop** (Lima) já escuta 80 e 443 — ele sobe em **8080**: [http://MacBook-Air-de-Gabriel.local:8080/](http://MacBook-Air-de-Gabriel.local:8080/). Para liberar a 80, feche o Rancher Desktop ou desligue o ingress dele.

`/api` continua no mesmo host; o Vite encaminha para `127.0.0.1:5230`.
