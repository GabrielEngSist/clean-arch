using Dev.Time.Tracker.Domain.Ranking;

namespace Dev.Time.Tracker.Api;

public static class RankingResponse
{
    public static object From(RankingResult r) => new
    {
        r.Title,
        r.Index,
        playedHours = r.Hours,
        hoursUsedFrom = r.HoursUsedFrom,
        xpPerHour = r.XpPerHour,
        n = r.N,
        p = r.P,
        hmax = r.Hmax,
        totalXp = r.TotalXp,
        immortalXp = r.ImmortalXp,
        progressInRanking = r.ProgressInRanking,
        progressToImmortal = r.ProgressToImmortal,
        currentRankingXp = r.CurrentRankingXp,
        nextRankingXp = r.NextRankingXp,
        remainingXp = r.RemainingXp,
        remainingHours = r.RemainingHours,
        nextTitle = r.NextTitle,
        excessXp = r.ExcessXp,
        isImmortal = r.IsImmortal,
        table = r.Table.Select(l => new
        {
            ranking = l.Title,
            index = l.Index,
            minimumHours = l.MinimumHours,
            minimumXp = l.MinimumXp,
            achievedAt = l.AchievedAt is null
                ? null
                : l.AchievedAt.Value.ToString("yyyy-MM-dd'T'HH:mm:ss")
        }),
        report = r.Report
    };
}
