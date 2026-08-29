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

O ranking usa as **horas da atividade principal** quando existem; senão as produtivas; senão as brutas. Também pode ser calculado sozinho com `horas_jogadas`.

Parâmetros iniciais: `N = 10`, `p = 2`, `XP_por_hora = 100`. São configuráveis.

### Algoritmo

```
Hmax        ← N × 1000
XP_Imortal  ← Hmax × XP_por_hora
XP_total    ← horas_jogadas × XP_por_hora

para i de 0 até 13:
    T(i)          ← 0 se i = 0; Hmax se i = 13; senão Hmax × (i/13)^p
    XP_limite(i)  ← T(i) × XP_por_hora

se XP_total ≥ XP_Imortal:
    ranking ← Imortal; progresso ← 100%; excedente ← XP_total − XP_Imortal
senão:
    i ← floor(13 × (XP_total / XP_Imortal)^(1/p))   # limitado a [0, 13]
    progresso ← (XP_total − XP_limite(i)) / (XP_limite(i+1) − XP_limite(i)) × 100
    XP_faltante ← XP_limite(i+1) − XP_total
    horas_faltantes ← XP_faltante / XP_por_hora

progresso_Imortal ← min(100, XP_total / XP_Imortal × 100)
```

Nenhum arredondamento no meio do caminho. Só a apresentação usa casas decimais.

### Exemplo oficial (N=10, p=2, XP/h=100, 2.500 h)

| Passo | Valor |
|---|---|
| 1. Hmax | 10.000 h |
| 2. XP Imortal | 1.000.000 |
| 3. XP total | 250.000 |
| 4. Ranking | índice 6 → **Fanático** |
| 5. XP mínimo atual | 10.000 × (6/13)² × 100 ≈ 213.017,75 |
| 6. XP do próximo (Especialista) | 10.000 × (7/13)² × 100 ≈ 289.940,83 |
| 7. XP que falta | ≈ 39.940,83 |
| 8. Horas que faltam | ≈ 399,41 h |
| 9. Progresso no ranking | ≈ 48,08% |
| 10. Progresso até Imortal | 25% |

### Quatro cenários (mesmos N, p, XP/h)

| Perfil | Horas | Ranking | Próximo | Notas |
|---|---|---|---|---|
| Iniciante | 10 | Iniciante | Novato | T(1) ≈ 59,2 h |
| Intermediário | 2.500 | Fanático | Especialista | exemplo oficial |
| Perto de Imortal | 9.500 | Grão Mestre | Imortal | 95% do caminho |
| Acima de Imortal | 12.000 | Imortal | nenhum | 200.000 XP excedente |

Só ranking, sem calendário:

```bash
dotnet run --project src/Dev.Time.Tracker.Cli -- --horas-jogadas 2500 --xp-por-hora 100 --ranking-n 10 --ranking-p 2
```

`POST /api/ranking` aceita o mesmo payload. `GET /api/ranking/curvas?n=10` devolve a tabela de `p`.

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
