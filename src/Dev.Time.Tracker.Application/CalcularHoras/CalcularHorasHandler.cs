using Dev.Time.Tracker.Application.Common.Interfaces;
using Dev.Time.Tracker.Domain.Calculo;
using Dev.Time.Tracker.Domain.Calendario;
using Dev.Time.Tracker.Domain.Jornada;
using Dev.Time.Tracker.Domain.Localizacao;
using Dev.Time.Tracker.Domain.Ranking;
using MediatR;

namespace Dev.Time.Tracker.Application.CalcularHoras;

public sealed class CalcularHorasHandler
    : IRequestHandler<CalcularHorasQuery, ResultadoCalculo>
{
    private readonly ICatalogoFeriados _catalogoFeriados;

    public CalcularHorasHandler(ICatalogoFeriados catalogoFeriados)
    {
        _catalogoFeriados = catalogoFeriados;
    }

    public async Task<ResultadoCalculo> Handle(
        CalcularHorasQuery request,
        CancellationToken cancellationToken)
    {
        var ausentes = new List<VariavelAusente>();
        var avisos = new List<string>();

        if (request.DataInicial is null)
        {
            throw new ArgumentException("A data inicial é obrigatória e não foi informada.");
        }

        if (request.DataFinal is null)
        {
            throw new ArgumentException("A data final é obrigatória e não foi informada.");
        }

        if (request.DataFinal < request.DataInicial)
        {
            throw new ArgumentException("A data final deve ser maior ou igual à data inicial.");
        }

        if (request.HorasDiarias is < 0 or > 24)
        {
            throw new ArgumentException("A jornada diária deve estar entre 0 e 24 horas.");
        }

        if (request.PercentualProdutivo is < 0 or > 100)
        {
            throw new ArgumentException("O percentual produtivo deve estar entre 0 e 100.");
        }

        if (request.PercentualAtividadePrincipal is < 0 or > 100)
        {
            throw new ArgumentException("O percentual da atividade principal deve estar entre 0 e 100.");
        }

        if (request.HorasDiarias is > 0 and < 1)
        {
            avisos.Add($"A jornada diária informada é {request.HorasDiarias} hora(s). Se pretendia outra unidade, corrija o valor; nenhum ajuste foi inventado.");
        }

        if (request.PercentualProdutivo is > 0 and < 1)
        {
            avisos.Add($"O percentual produtivo informado é {request.PercentualProdutivo}%. Valores entre 0 e 100 são interpretados como porcentagem (70 = 70%).");
        }

        if (request.PercentualAtividadePrincipal is > 0 and < 1)
        {
            avisos.Add($"O percentual da atividade principal informado é {request.PercentualAtividadePrincipal}%.");
        }

        var localResultado = LocalTrabalhoParser.Interpretar(
            request.Local,
            request.Cidade,
            request.Estado,
            request.Pais);
        avisos.AddRange(localResultado.Avisos);

        var dias = DiasDaSemanaParser.Interpretar(request.DiasDaSemana, request.DiasDaSemanaLista);
        var periodicidade = PeriodicidadeParser.Interpretar(request.PeriodicidadeHorasExtras);

        if (dias is null)
        {
            ausentes.Add(new VariavelAusente(
                "Dias da semana",
                "Não foram informados os dias normalmente trabalhados.",
                "Sem essa informação não é possível identificar os dias úteis reais. O total de dias úteis ficou zerado.",
                "Dias úteis = quantidade de datas em [início, fim] cuja weekday ∈ {dias da jornada}"));
        }

        if (request.HorasDiarias is null)
        {
            ausentes.Add(new VariavelAusente(
                "Horas diárias",
                "A jornada normal de trabalho não foi informada.",
                "As horas normais, brutas, produtivas e da atividade principal não puderam ser fechadas.",
                "Horas normais = dias efetivamente trabalhados × HORAS_DIÁRIAS"));
        }

        if (localResultado.Local is null)
        {
            ausentes.Add(new VariavelAusente(
                "Local de trabalho",
                "Cidade, estado e país não foram informados.",
                "Feriados nacionais, estaduais e municipais não foram descontados automaticamente.",
                "Informe o local no formato 'Cidade, Estado, País' ou os campos separados. Feriados extras podem ser enviados manualmente."));
        }

        if (request.PercentualProdutivo is null)
        {
            ausentes.Add(new VariavelAusente(
                "Percentual produtivo",
                "O percentual médio de tempo efetivamente produtivo não foi informado.",
                "O total de horas produtivas permanece em aberto.",
                "Horas produtivas = horas brutas × PERCENTUAL_PRODUTIVO / 100"));
        }

        if (request.PercentualAtividadePrincipal is null)
        {
            ausentes.Add(new VariavelAusente(
                "Percentual da atividade principal",
                "O percentual dedicado diretamente à atividade principal não foi informado.",
                "O total de horas da atividade principal permanece em aberto.",
                "Horas da atividade principal = horas produtivas × PERCENTUAL_ATIVIDADE_PRINCIPAL / 100"));
        }

        if (request.HorasExtras is null)
        {
            ausentes.Add(new VariavelAusente(
                "Horas extras",
                "A média de horas extras não foi informada.",
                "O total de horas extras não foi calculado (nenhum zero foi inventado).",
                "Por dia: E × dias trabalhados. Por semana: E × (dias trabalhados ÷ dias na jornada). Por mês: E × fração real de meses do período."));
        }
        else if (periodicidade is null)
        {
            ausentes.Add(new VariavelAusente(
                "Periodicidade das horas extras",
                "A quantidade de horas extras foi informada, mas não se sabe se é por dia, semana ou mês.",
                "As horas extras não foram acumuladas.",
                "Informe DIA, SEMANA ou MÊS."));
        }

        if (request.DiasDeFeriasPorAno is null && (request.PeriodosDeFerias is null || request.PeriodosDeFerias.Count == 0))
        {
            ausentes.Add(new VariavelAusente(
                "Férias",
                "Não foram informados nem a cota anual de férias nem os períodos efetivamente gozados.",
                "Nenhum dia de férias foi descontado.",
                "Com cota anual: direito = soma, por ano civil, de (dias no trecho / dias do ano) × DIAS_DE_FÉRIAS, com ano completo = cota integral. Com datas: desconta-se cada dia da jornada dentro dos intervalos."));
        }

        var feriadosExtras = (request.FeriadosAdicionais ?? [])
            .Select(f => new Feriado(
                f.Data,
                string.IsNullOrWhiteSpace(f.Nome) ? "Feriado informado" : f.Nome,
                AbrangenciaFeriado.InformadoPeloUsuario))
            .ToList();

        var consulta = await _catalogoFeriados.ConsultarAsync(
            localResultado.Local,
            request.DataInicial.Value,
            request.DataFinal.Value,
            request.IncluirPontosFacultativos,
            feriadosExtras,
            cancellationToken);

        avisos.AddRange(consulta.Avisos);

        if (localResultado.Local is not null && !consulta.FeriadosNacionaisCobertos)
        {
            ausentes.Add(new VariavelAusente(
                "Feriados nacionais",
                $"Não foi possível obter feriados nacionais para {localResultado.Local.Pais ?? localResultado.Local.CodigoPais}.",
                "O desconto de feriados nacionais ficou incompleto.",
                "Informe feriados adicionais ou um país suportado."));
        }

        if (localResultado.Local is not null &&
            !string.IsNullOrWhiteSpace(localResultado.Local.Estado) &&
            !consulta.FeriadosEstaduaisCobertos)
        {
            ausentes.Add(new VariavelAusente(
                "Feriados estaduais",
                $"Não há catálogo automático de feriados estaduais para {localResultado.Local.Estado}, {localResultado.Local.Pais}.",
                "Feriados estaduais não foram descontados, salvo os informados manualmente.",
                "Envie feriadosAdicionais com as datas reais do estado."));
        }

        if (localResultado.Local is not null && string.IsNullOrWhiteSpace(localResultado.Local.Cidade))
        {
            ausentes.Add(new VariavelAusente(
                "Cidade",
                "O município do local de trabalho não foi informado.",
                "Feriados municipais não puderam ser aplicados.",
                "Informe a cidade ou as datas municipais em feriadosAdicionais."));
        }
        else if (localResultado.Local is not null &&
                 !string.IsNullOrWhiteSpace(localResultado.Local.Cidade) &&
                 !consulta.FeriadosMunicipaisCobertos)
        {
            ausentes.Add(new VariavelAusente(
                "Feriados municipais",
                $"A cidade '{localResultado.Local.Cidade}' não está no catálogo municipal embutido.",
                "Feriados municipais (aniversário da cidade, padroeiro etc.) não foram descontados automaticamente.",
                "Informe as datas municipais em feriadosAdicionais. Nenhuma data municipal foi inventada."));
        }

        var parametros = new ParametrosCalculo
        {
            DataInicial = request.DataInicial.Value,
            DataFinal = request.DataFinal.Value,
            Local = localResultado.Local,
            HorasDiarias = request.HorasDiarias,
            DiasTrabalho = dias,
            PercentualProdutivo = request.PercentualProdutivo,
            PercentualAtividadePrincipal = request.PercentualAtividadePrincipal,
            HorasExtras = request.HorasExtras,
            PeriodicidadeExtras = periodicidade,
            DiasFeriasPorAno = request.DiasDeFeriasPorAno,
            PeriodosFerias = (request.PeriodosDeFerias ?? [])
                .Select(p => new PeriodoAusencia(p.Inicio, p.Fim, p.Motivo))
                .ToList(),
            Afastamentos = (request.Afastamentos ?? [])
                .Select(p => new PeriodoAusencia(p.Inicio, p.Fim, p.Motivo))
                .ToList(),
            Feriados = consulta.Feriados,
            VariaveisAusentes = ausentes,
            Avisos = avisos
        };

        var resultado = CalculadoraHoras.Calcular(parametros);
        var ranking = TentarRanking(resultado, request);
        if (ranking is null)
        {
            return resultado;
        }

        return resultado with
        {
            Ranking = ranking,
            Relatorio = resultado.Relatorio + Environment.NewLine + ranking.Relatorio
        };
    }

    private static ResultadoRanking? TentarRanking(ResultadoCalculo resultado, CalcularHorasQuery request)
    {
        decimal? horas;
        string origem;
        if (resultado.Totais.TotalHorasAtividadePrincipal is not null)
        {
            horas = resultado.Totais.TotalHorasAtividadePrincipal;
            origem = "horas da atividade principal";
        }
        else if (resultado.Totais.TotalHorasProdutivas is not null)
        {
            horas = resultado.Totais.TotalHorasProdutivas;
            origem = "horas efetivamente produtivas";
        }
        else if (resultado.Totais.TotalHorasBrutas is not null)
        {
            horas = resultado.Totais.TotalHorasBrutas;
            origem = "horas brutas trabalhadas";
        }
        else
        {
            return null;
        }

        var n = (double)(request.RankingN ?? (decimal)CalculadoraRanking.NPadrao);
        var p = (double)(request.RankingP ?? (decimal)CalculadoraRanking.PPadrao);
        var xp = (double)(request.XpPorHora ?? (decimal)CalculadoraRanking.XpPorHoraPadrao);

        return CalculadoraRanking.Calcular((double)horas.Value, xp, n, p, origem);
    }
}
