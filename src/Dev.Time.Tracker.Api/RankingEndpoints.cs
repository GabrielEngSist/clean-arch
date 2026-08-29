using Dev.Time.Tracker.Contracts;
using Dev.Time.Tracker.Domain.Ranking;

namespace Dev.Time.Tracker.Api;

public static class RankingEndpoints
{
    public static WebApplication MapRankingEndpoints(this WebApplication app)
    {
        app.MapPost("/api/ranking", Calcular)
            .WithName("CalcularRanking")
            .WithSummary("Calcula o título de ranking a partir de horas jogadas, XP/h, N e p.");

        app.MapGet("/api/ranking/curvas", Curvas)
            .WithName("CompararCurvasRanking")
            .WithSummary("Compara os limites T(i) para vários valores de p, com N informado.");

        return app;
    }

    private static IResult Calcular(RankingRequest request)
    {
        try
        {
            var resultado = CalculadoraRanking.Calcular(
                request.HorasJogadas,
                request.XpPorHora ?? CalculadoraRanking.XpPorHoraPadrao,
                request.N ?? CalculadoraRanking.NPadrao,
                request.P ?? CalculadoraRanking.PPadrao,
                request.OrigemDasHoras ?? "horas jogadas");

            return Results.Ok(RankingResposta.De(resultado));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { erro = ex.Message });
        }
    }

    private static IResult Curvas(double n = 10)
    {
        if (n <= 0)
        {
            return Results.BadRequest(new { erro = "N deve ser maior que zero." });
        }

        double[] ps = [1, 1.5, 2, 2.5, 3];
        var comparacao = CalculadoraRanking.CompararCurvas(n, ps);
        return Results.Ok(new
        {
            n,
            hmax = n * 1_000d,
            curvas = comparacao.Select(kv => new
            {
                p = kv.Key,
                limites = kv.Value.Select(l => new
                {
                    ranking = l.Titulo,
                    indice = l.Indice,
                    horasMinimas = l.HorasMinimas
                })
            })
        });
    }
}
