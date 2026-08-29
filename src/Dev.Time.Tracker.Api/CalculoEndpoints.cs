using Dev.Time.Tracker.Application.CalcularHoras;
using Dev.Time.Tracker.Contracts;
using Dev.Time.Tracker.Domain.Calculo;
using MediatR;

namespace Dev.Time.Tracker.Api;

public static class CalculoEndpoints
{
    public static WebApplication MapCalculoEndpoints(this WebApplication app)
    {
        app.MapGet("/api/saude", () => Results.Ok(new { status = "ok", versao = "1.0", runtime = ".NET 10" }));

        app.MapPost("/api/calcular", CalcularAsync)
            .WithName("CalcularHoras")
            .WithSummary("Calcula horas de experiência profissional com calendário real.");

        return app;
    }

    private static async Task<IResult> CalcularAsync(
        CalcularHorasRequest request,
        ISender sender,
        CancellationToken cancellationToken)
    {
        try
        {
            var query = Mapear(request);
            var resultado = await sender.Send(query, cancellationToken);
            return Results.Ok(MapearResposta(resultado));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { erro = ex.Message });
        }
    }

    public static CalcularHorasQuery Mapear(CalcularHorasRequest request) => new()
    {
        DataInicial = request.DataInicial,
        DataFinal = request.DataFinal,
        Local = request.Local,
        Cidade = request.Cidade,
        Estado = request.Estado,
        Pais = request.Pais,
        HorasDiarias = request.HorasDiarias,
        DiasDaSemana = request.DiasDaSemana,
        DiasDaSemanaLista = request.DiasDaSemanaLista,
        PercentualProdutivo = request.PercentualProdutivo,
        PercentualAtividadePrincipal = request.PercentualAtividadePrincipal,
        HorasExtras = request.HorasExtras,
        PeriodicidadeHorasExtras = request.PeriodicidadeHorasExtras,
        DiasDeFeriasPorAno = request.DiasDeFeriasPorAno,
        PeriodosDeFerias = request.PeriodosDeFerias?
            .Select(p => new PeriodoEntrada { Inicio = p.Inicio, Fim = p.Fim, Motivo = p.Motivo })
            .ToList(),
        Afastamentos = request.Afastamentos?
            .Select(p => new PeriodoEntrada { Inicio = p.Inicio, Fim = p.Fim, Motivo = p.Motivo })
            .ToList(),
        IncluirPontosFacultativos = request.IncluirPontosFacultativos,
        FeriadosAdicionais = request.FeriadosAdicionais?
            .Select(f => new FeriadoEntrada { Data = f.Data, Nome = f.Nome })
            .ToList(),
        RankingN = request.RankingN,
        RankingP = request.RankingP,
        XpPorHora = request.XpPorHora
    };

    private static object MapearResposta(ResultadoCalculo resultado) => new
    {
        variaveisAusentes = resultado.VariaveisAusentes.Select(v => new
        {
            v.Nome,
            v.Descricao,
            v.Impacto,
            v.FormulaParametrizada
        }),
        avisos = resultado.Avisos,
        etapas = resultado.Etapas.Select(e => new
        {
            e.Numero,
            e.Titulo,
            e.Descricao,
            e.Valor,
            e.Unidade,
            e.Detalhes
        }),
        porAno = resultado.PorAno,
        feriados = resultado.Feriados.Select(f => new
        {
            data = f.Data,
            f.Nome,
            abrangencia = f.Abrangencia.ToString(),
            f.CaiuEmDiaUtil,
            f.Facultativo
        }),
        totais = new
        {
            resultado.Totais.TotalDiasCorridos,
            resultado.Totais.TotalDiasUteisPossiveis,
            resultado.Totais.TotalDiasEfetivamenteTrabalhados,
            resultado.Totais.TotalHorasNormais,
            resultado.Totais.TotalHorasExtras,
            resultado.Totais.TotalHorasBrutas,
            resultado.Totais.TotalHorasProdutivas,
            resultado.Totais.TotalHorasAtividadePrincipal
        },
        ferias = new
        {
            resultado.FeriasPorEstimativa,
            resultado.FeriasCalendarioProporcionais,
            resultado.FeriasDiasUteisEstimados
        },
        ranking = resultado.Ranking is null ? null : new
        {
            resultado.Ranking.Titulo,
            resultado.Ranking.Indice,
            resultado.Ranking.Horas,
            horasUtilizadasDe = resultado.Ranking.HorasUtilizadasDe,
            xpPorHora = resultado.Ranking.XpPorHora,
            n = resultado.Ranking.N,
            p = resultado.Ranking.P,
            hmax = resultado.Ranking.Hmax,
            xpTotal = resultado.Ranking.XpTotal,
            xpImortal = resultado.Ranking.XpImortal,
            progressoNoRanking = resultado.Ranking.ProgressoNoRanking,
            progressoAteImortal = resultado.Ranking.ProgressoAteImortal,
            xpAtualDoRanking = resultado.Ranking.XpAtualDoRanking,
            xpProximoRanking = resultado.Ranking.XpProximoRanking,
            xpRestante = resultado.Ranking.XpRestante,
            horasRestantes = resultado.Ranking.HorasRestantes,
            proximoTitulo = resultado.Ranking.ProximoTitulo,
            xpExcedente = resultado.Ranking.XpExcedente,
            eImortal = resultado.Ranking.EImortal,
            tabela = resultado.Ranking.Tabela.Select(l => new
            {
                l.Indice,
                l.Titulo,
                l.HorasMinimas,
                l.XpMinimo
            })
        },
        relatorio = resultado.Relatorio
    };
}
