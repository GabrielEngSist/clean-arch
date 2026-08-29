# Dev.Time.Tracker

Calcula **horas de experiência profissional** no calendário real (feriados, férias, afastamentos) e devolve um **título de ranking** a partir dessas horas. Variáveis omitidas não são inventadas.

Requer **.NET SDK 10** (`global.json`: 10.0.400).

## Executar

```bash
dotnet test Dev.Time.Tracker.slnx
dotnet run --project src/Dev.Time.Tracker.Api
dotnet run --project src/Dev.Time.Tracker.Cli -- --json samples/exemplo-sao-paulo.json
dotnet run --project src/Dev.Time.Tracker.Cli -- --horas-jogadas 2500
```

| Superfície | Endereço / comando |
|---|---|
| UI | http://localhost:5230 |
| OpenAPI | http://localhost:5230/openapi/v1.json |
| CLI (ajuda) | `dotnet run --project src/Dev.Time.Tracker.Cli -- --help` |
| Exemplos HTTP | `requests/CalcularHoras.http`, `requests/CalcularRanking.http` |

## API

| Método | Rota | Função |
|---|---|---|
| `GET` | `/api/saude` | Health check |
| `POST` | `/api/calcular` | Horas no calendário + ranking |
| `POST` | `/api/ranking` | Ranking a partir de `horasJogadas` |
| `GET` | `/api/ranking/curvas?n=10` | Tabela `T(i)` para vários `p` |

`POST /api/calcular` (campos omitidos entram como pendência, com a fórmula):

```json
{
  "dataInicial": "2020-01-15",
  "dataFinal": "2024-12-31",
  "local": "São Paulo, SP, Brasil",
  "horasDiarias": 8,
  "diasDaSemana": "seg, ter, qua, qui, sex",
  "percentualProdutivo": 70,
  "percentualAtividadePrincipal": 80,
  "horasExtras": 2,
  "periodicidadeHorasExtras": "semana",
  "diasDeFeriasPorAno": 30,
  "periodosDeFerias": [{ "inicio": "2023-01-02", "fim": "2023-01-31", "motivo": "férias" }],
  "afastamentos": [{ "inicio": "2022-03-01", "fim": "2022-03-15", "motivo": "licença" }],
  "incluirPontosFacultativos": true,
  "feriadosAdicionais": [{ "data": "2024-11-20", "nome": "Municipal extra" }],
  "rankingN": 10,
  "rankingP": 2,
  "xpPorHora": 100
}
```

`local` pode ser substituído por `cidade`, `estado` e `pais`. Dias da semana aceitam `seg-sex`, `seg a sex` ou lista. Horas extras: `dia`, `semana` ou `mes`.

`POST /api/ranking`:

```json
{ "horasJogadas": 2500, "xpPorHora": 100, "n": 10, "p": 2 }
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

`p = 1` espaça os títulos de forma linear; `p > 1` deixa o começo barato e o Imortal caro. Limites por `p`: `GET /api/ranking/curvas?n=10`.

## CLI

```
--inicio --fim --local --horas-diarias --dias
--produtivo --atividade-principal
--extras --extras-periodo dia|semana|mes
--ferias --periodos-ferias --afastamentos
--sem-facultativos --json
--ranking-n --ranking-p --xp-por-hora --horas-jogadas
```

Períodos: `AAAA-MM-DD:AAAA-MM-DD:motivo`, separados por `;`.

## Arquitetura

```
src/Dev.Time.Tracker.Api             UI estática + endpoints
src/Dev.Time.Tracker.Cli             relatório em texto
src/Dev.Time.Tracker.Contracts       DTOs
src/Dev.Time.Tracker.Application     caso de uso (MediatR)
src/Dev.Time.Tracker.Domain          calendário, horas, ranking
src/Dev.Time.Tracker.Infrastructure  feriados (Brasil + Nager.Date)
tests/Dev.Time.Tracker.UnitTests
samples/                             JSON de exemplo
```
