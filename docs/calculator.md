# Calculadora de horas e ranking

A tela `/` (e o CLI) calculam **horas de experiência profissional** no calendário real e um **título de ranking**. Variáveis omitidas não são inventadas: viram pendência na resposta.

A SPA sincroniza o formulário com a query string (`startDate`, `location`, `theme`, …). **Copiar link curto** grava parâmetros em `POST /api/shares` e abre `/s/{id}`.

## Como usar na UI

1. Abra http://localhost:5173/
2. Informe início, fim, local, jornada, extras, férias/afastamentos
3. Calcule — o painel mostra horas e o caminho de ranking
4. Opcional: aplicar XP ao herói logado (ficha) via horas no ledger

Exemplos JSON: [`samples/example-sao-paulo.json`](../samples/example-sao-paulo.json), [`samples/example-ranking-2500.json`](../samples/example-ranking-2500.json). HTTP: [`requests/CalculateHours.http`](../requests/CalculateHours.http), [`requests/CalculateRanking.http`](../requests/CalculateRanking.http).

## API

`POST /api/calculate-hours`:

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

`location` pode ser `city` + `state` + `country`. Dias: `seg-sex`, `seg a sex` ou lista. Extras: `dia` / `semana` / `mes` (ou `day` / `week` / `month`).

`POST /api/ranking`:

```json
{ "playedHours": 2500, "xpPerHour": 100, "n": 10, "p": 2 }
```

`GET /api/ranking/curves?n=10` — tabela `T(i)` para vários `p`.

`POST /api/shares` / `GET /api/shares/{id}` — link curto (arquivo em `App_Data` da API).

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

- Brasil: feriados nacionais oficiais (Páscoa Meeus; Consciência Negra a partir de 2024), 27 UFs e capitais/cidades grandes. Carnaval e Corpus Christi entram como facultativos (`incluirPontosFacultativos` / `includeOptionalHolidays`, padrão `true`).
- Outros países: [Nager.Date](https://date.nager.at/).
- Município fora do catálogo: `feriadosAdicionais` / `additionalHolidays`.
- Cota de férias: ano civil completo recebe a cota inteira; ano parcial é proporcional.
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

Exemplo (2500 h): **Fanático**, 250 000 / 1 000 000 XP, ~48% no rank, 25% até Imortal.

`p = 1` espaça títulos de forma linear; `p > 1` deixa o começo barato e o Imortal caro.

## CLI

```bash
dotnet run --project src/Dev.Time.Tracker.Cli -- --json samples/example-sao-paulo.json
dotnet run --project src/Dev.Time.Tracker.Cli -- --played-hours 2500
dotnet run --project src/Dev.Time.Tracker.Cli -- --help
```

Flags: `--start --end --location --daily-hours --weekdays --productivity --primary-activity --overtime --overtime-period --vacation-days-per-year --vacation-periods --leave-periods --exclude-optional-holidays --json --ranking-n --ranking-p --xp-per-hour --played-hours`.

Períodos: `YYYY-MM-DD:YYYY-MM-DD:reason`, separados por `;`.
