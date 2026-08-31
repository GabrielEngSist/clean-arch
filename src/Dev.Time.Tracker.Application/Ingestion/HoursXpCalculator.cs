using Dev.Time.Tracker.Domain.Experience;
using Dev.Time.Tracker.Domain.Ranking;

namespace Dev.Time.Tracker.Application.Ingestion;

public sealed class HoursXpCalculator : IHoursXpCalculator
{
    public HoursXpResult Calculate(double hours, double? xpPerHour)
    {
        var xp = xpPerHour is null or <= 0 ? RankingCalculator.DefaultXpPerHour : xpPerHour.Value;
        var ranking = RankingCalculator.Calculate(hours, xp, RankingCalculator.DefaultN, RankingCalculator.DefaultP, "horas jogadas");
        return new HoursXpResult(hours, ranking.TotalXp, ranking.Title, ranking.Index);
    }
}

public sealed class CooperativeMentorshipXpPolicy : IMentorshipXpPolicy
{
    public double DailyCap => 100;

    public double ForQuest(XpSource questSource, bool isBoss, bool classChanged)
    {
        if (classChanged)
        {
            return 50;
        }

        if (isBoss)
        {
            return 15;
        }

        return questSource is XpSource.Quest or XpSource.Sidequest ? 5 : 0;
    }
}
