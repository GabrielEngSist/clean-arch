using Dev.Time.Tracker.Domain.Ranking;

namespace Dev.Time.Tracker.Api;

public static class RankingResposta
{
    public static object De(ResultadoRanking r) => new
    {
        r.Titulo,
        r.Indice,
        horasJogadas = r.Horas,
        horasUtilizadasDe = r.HorasUtilizadasDe,
        xpPorHora = r.XpPorHora,
        n = r.N,
        p = r.P,
        hmax = r.Hmax,
        xpTotal = r.XpTotal,
        xpImortal = r.XpImortal,
        progressoNoRanking = r.ProgressoNoRanking,
        progressoAteImortal = r.ProgressoAteImortal,
        xpAtualDoRanking = r.XpAtualDoRanking,
        xpProximoRanking = r.XpProximoRanking,
        xpRestante = r.XpRestante,
        horasRestantes = r.HorasRestantes,
        proximoTitulo = r.ProximoTitulo,
        xpExcedente = r.XpExcedente,
        eImortal = r.EImortal,
        tabela = r.Tabela.Select(l => new
        {
            ranking = l.Titulo,
            indice = l.Indice,
            horasMinimas = l.HorasMinimas,
            xpMinimo = l.XpMinimo
        }),
        relatorio = r.Relatorio
    };
}
