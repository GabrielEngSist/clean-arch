# Dev.Time.Tracker

Aplicação **.NET 10** que calcula horas de experiência profissional com calendário real e devolve um **título de ranking** a partir dessas horas.

## Horas de experiência

Percorre cada dia entre a data inicial e a final:

1. Dias corridos (intervalo inclusivo)
2. Dias da jornada informada
3. Feriados nacionais em dia útil
4. Feriados estaduais e municipais do local
5. Férias (datas explícitas ou cota proporcional/completa)
6. Afastamentos
7. Horas normais
8. Horas extras (à parte)
9. Horas produtivas
10. Horas da atividade principal

Variáveis omitidas **não são inventadas**.

## Ranking

Os 14 títulos, nesta ordem:

Iniciante → Novato → Amador → Hobby → Entusiasta → Dedicado → Fanático → Especialista → Prodígio → Campeão → Cérebro → Legend → Grão Mestre → Imortal

```
Hmax = N × 10³
XP_total = horas × XP_por_hora
T(i) = Hmax × (i / 13)^p
XP_limite(i) = T(i) × XP_por_hora
i = floor(13 × (XP_total / XP_Imortal)^(1/p))
```

O ranking usa as **horas da atividade principal** quando existem; senão as produtivas; senão as brutas.

Parâmetros iniciais: `N = 10`, `p = 2`, `XP_por_hora = 100`. São configuráveis.

### O que `p` muda

Com `N = 10` (`Hmax = 10.000 h`):

| p | Efeito |
|---|---|
| 1 | Linear: os títulos avançam em passos iguais de horas |
| 1,5 | Começo mais rápido, meio mais espaçado |
| 2 | Curva padrão: os primeiros títulos vêm cedo; Especialista+ exigem bem mais horas |
| 2,5 | Ainda mais tempo concentrado no topo |
| 3 | Quase todo o esforço está nos últimos rankings |

`p > 1` deixa os primeiros títulos baratos e o Imortal caro. `p = 1` distribui as 10.000 h de forma uniforme. `T(0)` é sempre 0 e `T(13)` é sempre `Hmax`.

Horas mínimas para cada título com `N = 10` (`Hmax = 10.000`):

| i | Título | p=1 | p=1,5 | p=2 | p=2,5 | p=3 |
|---|---|---|---|---|---|---|
| 0 | Iniciante | 0,0 | 0,0 | 0,0 | 0,0 | 0,0 |
| 1 | Novato | 769,2 | 213,3 | 59,2 | 16,4 | 4,6 |
| 2 | Amador | 1.538,5 | 603,4 | 236,7 | 92,8 | 36,4 |
| 3 | Hobby | 2.307,7 | 1.108,6 | 532,5 | 255,8 | 122,9 |
| 4 | Entusiasta | 3.076,9 | 1.706,8 | 946,7 | 525,2 | 291,3 |
| 5 | Dedicado | 3.846,2 | 2.385,3 | 1.479,3 | 917,4 | 569,0 |
| 6 | Fanático | 4.615,4 | 3.135,5 | 2.130,2 | 1.447,2 | 983,2 |
| 7 | Especialista | 5.384,6 | 3.951,2 | 2.899,4 | 2.127,6 | 1.561,2 |
| 8 | Prodígio | 6.153,8 | 4.827,5 | 3.787,0 | 2.970,8 | 2.330,5 |
| 9 | Campeão | 6.923,1 | 5.760,3 | 4.792,9 | 3.987,9 | 3.318,2 |
| 10 | Cérebro | 7.692,3 | 6.746,6 | 5.917,2 | 5.189,7 | 4.551,7 |
| 11 | Legend | 8.461,5 | 7.783,5 | 7.159,8 | 6.586,0 | 6.058,3 |
| 12 | Grão Mestre | 9.230,8 | 8.868,6 | 8.520,7 | 8.186,4 | 7.865,3 |
| 13 | Imortal | 10.000,0 | 10.000,0 | 10.000,0 | 10.000,0 | 10.000,0 |

## Como executar

```bash
dotnet test Dev.Time.Tracker.slnx
dotnet run --project src/Dev.Time.Tracker.Api
```

- UI: `http://localhost:5230`
- API: `POST /api/calcular`
- CLI: `dotnet run --project src/Dev.Time.Tracker.Cli -- --json samples/exemplo-sao-paulo.json`

## Arquitetura

```
Dev.Time.Tracker.Api            UI + POST /api/calcular
Dev.Time.Tracker.Cli            relatório em texto
Dev.Time.Tracker.Contracts      DTOs
Dev.Time.Tracker.Application    caso de uso
Dev.Time.Tracker.Domain         calendário, calculadora e ranking
Dev.Time.Tracker.Infrastructure feriados (Brasil + Nager.Date)
```
