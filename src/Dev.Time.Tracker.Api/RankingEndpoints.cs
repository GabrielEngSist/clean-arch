using Dev.Time.Tracker.Contracts;
using Dev.Time.Tracker.Domain.Ranking;

namespace Dev.Time.Tracker.Api;

public static class RankingEndpoints
{
    public static WebApplication MapRankingEndpoints(this WebApplication app)
    {
        app.MapPost("/api/ranking", Calculate)
            .WithName("CalculateRanking")
            .WithSummary("Calculates the ranking title from played hours, XP/h, N and p.");

        app.MapGet("/api/ranking/curves", Curves)
            .WithName("CompareRankingCurves")
            .WithSummary("Compares T(i) thresholds for several p values, given N.");

        return app;
    }

    private static IResult Calculate(RankingRequest request)
    {
        try
        {
            var result = RankingCalculator.Calculate(
                request.PlayedHours,
                request.XpPerHour ?? RankingCalculator.DefaultXpPerHour,
                request.N ?? RankingCalculator.DefaultN,
                request.P ?? RankingCalculator.DefaultP,
                request.HoursSource ?? "horas jogadas");

            return Results.Ok(RankingResponse.From(result));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { error = ex.Message });
        }
    }

    private static IResult Curves(double n = 10)
    {
        if (n <= 0)
        {
            return Results.BadRequest(new { error = "N must be greater than zero." });
        }

        double[] ps = [1, 1.5, 2, 2.5, 3];
        var comparison = RankingCalculator.CompareCurves(n, ps);
        return Results.Ok(new
        {
            n,
            hmax = n * 1_000d,
            curves = comparison.Select(kv => new
            {
                p = kv.Key,
                thresholds = kv.Value.Select(l => new
                {
                    ranking = l.Title,
                    index = l.Index,
                    minimumHours = l.MinimumHours
                })
            })
        });
    }
}
