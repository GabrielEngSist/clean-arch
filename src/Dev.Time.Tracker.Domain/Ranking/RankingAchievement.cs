namespace Dev.Time.Tracker.Domain.Ranking;

public static class RankingAchievement
{
    public static readonly TimeOnly WorkdayStart = new(8, 0);

    public static RankingResult AttachDates(
        RankingResult ranking,
        IReadOnlyList<DateOnly> workedDates,
        decimal? dailyHours,
        DateOnly startDate)
    {
        var achieved = new DateTime?[RankingTitles.Count];
        achieved[0] = startDate.ToDateTime(WorkdayStart);

        if (workedDates.Count > 0 && ranking.Hours > 0)
        {
            var hoursPerDay = ranking.Hours / workedDates.Count;
            var clockHours = (double)(dailyHours is > 0 ? dailyHours.Value : 8m);
            var nextIndex = 1;
            var accumulated = 0d;

            for (var day = 0; day < workedDates.Count && nextIndex < RankingTitles.Count; day++)
            {
                var before = accumulated;
                accumulated += hoursPerDay;

                while (nextIndex < RankingTitles.Count &&
                       ranking.Table[nextIndex].MinimumHours <= accumulated + 1e-9)
                {
                    var needed = Math.Max(0, ranking.Table[nextIndex].MinimumHours - before);
                    var fraction = hoursPerDay <= 0 ? 0 : Math.Clamp(needed / hoursPerDay, 0, 1);
                    achieved[nextIndex] = AtWorkClock(workedDates[day], fraction, clockHours);
                    nextIndex++;
                }
            }
        }

        var table = ranking.Table
            .Select((row, index) => row with { AchievedAt = achieved[index] })
            .ToList();

        return ranking with { Table = table };
    }

    private static DateTime AtWorkClock(DateOnly date, double fraction, double clockHours)
    {
        var minutes = (int)Math.Round(fraction * clockHours * 60d, MidpointRounding.AwayFromZero);
        var elapsed = TimeSpan.FromMinutes(minutes);
        var clock = WorkdayStart.ToTimeSpan() + elapsed;
        if (clock >= TimeSpan.FromDays(1))
        {
            clock = new TimeSpan(23, 59, 0);
        }

        return date.ToDateTime(TimeOnly.FromTimeSpan(clock));
    }
}
