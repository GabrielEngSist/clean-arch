# Horas de experiência profissional

Aplicação **.NET 10** em Clean Architecture que calcula as horas de experiência profissional acumuladas em um período, usando **dias úteis reais** do calendário do local informado — não médias anuais.

O projeto vive em `horas-experiencia/` e não altera o exemplo GymManagement já existente neste repositório.

## O que o cálculo faz

Percorre cada dia entre a data inicial e a data final e:

1. Conta os dias corridos (intervalo inclusivo).
2. Identifica os dias da jornada informada (ex.: segunda a sexta).
3. Desconta feriados nacionais que caem em dia da jornada.
4. Desconta feriados estaduais e municipais aplicáveis ao local.
5. Desconta férias (datas explícitas ou cota proporcional/completa no intervalo).
6. Desconta afastamentos, licenças e ausências informados.
7. Calcula as horas normais (`dias trabalhados × jornada diária`).
8. Acrescenta horas extras à parte (por dia, semana ou mês).
9. Aplica o percentual de tempo efetivamente produtivo.
10. Aplica o percentual dedicado à atividade principal.

Ao final informa, em separado:

- total de dias úteis possíveis
- total de dias efetivamente trabalhados
- total de horas normais
- total de horas extras
- total de horas brutas
- total de horas efetivamente produtivas
- total de horas da atividade principal

**Nenhum valor omitido é inventado.** A resposta lista as variáveis faltantes e mostra a fórmula parametrizada correspondente.

## Calendário

- **Brasil:** feriados nacionais oficiais (incluindo Sexta-feira Santa e, a partir de 2024, Consciência Negra), feriados estaduais das 27 UFs e feriados municipais das capitais e de cidades de grande porte. Carnaval e Corpus Christi entram como *pontos facultativos*, desligáveis.
- **Outros países:** feriados nacionais (e estaduais quando a fonte pública os discrimina) via [Nager.Date](https://date.nager.at). Feriados municipais não são inventados — devem ser enviados em `feriadosAdicionais`.
- Feriados que caem fora da jornada (ex.: Independência em um sábado, se a jornada é seg–sex) **não** reduzem os dias úteis.

## Como executar

Pré-requisito: SDK .NET 10 (`10.0.400` ou feature band 10.0).

```bash
cd horas-experiencia
dotnet test
dotnet run --project src/HorasExperiencia.Api
```

A interface web abre em `http://localhost:5230`. A API está em `POST /api/calcular` e o contrato OpenAPI em `/openapi/v1.json`.

CLI:

```bash
dotnet run --project src/HorasExperiencia.Cli -- \
  --inicio 2020-01-15 \
  --fim 2024-12-31 \
  --local "São Paulo, SP, Brasil" \
  --horas-diarias 8 \
  --dias "seg,ter,qua,qui,sex" \
  --produtivo 70 \
  --atividade-principal 80 \
  --extras 2 \
  --extras-periodo semana \
  --ferias 30
```

Ou `--json samples/exemplo-sao-paulo.json`.

## Arquitetura

```
HorasExperiencia.Api            UI + POST /api/calcular
HorasExperiencia.Cli            relatório em texto
HorasExperiencia.Contracts      DTOs
HorasExperiencia.Application    caso de uso (MediatR)
HorasExperiencia.Domain         calendário, parsers e calculadora
HorasExperiencia.Infrastructure Nager.Date + catálogo brasileiro
```

A camada de domínio não depende da API nem de HTTP. Feriados do Brasil são gerados no domínio a partir da Páscoa gregoriana e de tabelas oficiais/estaduais/municipais.

## Férias sem datas específicas

Se apenas a cota anual é informada, o direito no intervalo é:

- ano civil completo coberto pelo período → cota integral
- ano parcial → `cota × dias do trecho / dias do ano`

Esse direito em dias corridos é convertido para dias da jornada (`× dias trabalhados na semana ÷ 7`) e descontado dos dias úteis restantes. Se as datas de gozo forem informadas, elas prevalecem e nenhum dia extra é inventado.
