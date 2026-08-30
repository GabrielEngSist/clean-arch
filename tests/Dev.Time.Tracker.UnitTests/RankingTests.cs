using Dev.Time.Tracker.Domain.Ranking;

namespace Dev.Time.Tracker.UnitTests;

public class RankingTests
{
    [Fact]
    public void Official_2500_hours_example_is_fanatic()
    {
        var r = RankingCalculator.Calculate(2500, 100, 10, 2, "exemplo");
        var t6 = 10_000d * 36d / 169d;
        var t7 = 10_000d * 49d / 169d;

        Assert.Equal(10_000, r.Hmax);
        Assert.Equal(1_000_000, r.ImmortalXp);
        Assert.Equal(250_000, r.TotalXp);
        Assert.Equal(6, r.Index);
        Assert.Equal("Fanático", r.Title);
        Assert.Equal("Especialista", r.NextTitle);
        Assert.False(r.IsImmortal);
        Assert.Equal(t6 * 100, r.CurrentRankingXp, 8);
        Assert.Equal(t7 * 100, r.NextRankingXp!.Value, 8);
        Assert.Equal((t7 * 100) - 250_000, r.RemainingXp, 8);
        Assert.Equal(t7 - 2500, r.RemainingHours, 8);
        Assert.Equal(((250_000 - t6 * 100) / (t7 * 100 - t6 * 100)) * 100, r.ProgressInRanking, 8);
        Assert.Equal(25, r.ProgressToImmortal);
    }

    [Fact]
    public void Beginner_with_few_hours()
    {
        var r = RankingCalculator.Calculate(10, 100, 10, 2, "teste");
        Assert.Equal("Iniciante", r.Title);
        Assert.Equal(0, r.Index);
        Assert.Equal("Novato", r.NextTitle);
        Assert.True(r.RemainingHours > 0);
    }

    [Fact]
    public void Intermediate_matches_fanatic_at_2500()
    {
        var r = RankingCalculator.Calculate(2500, 100, 10, 2, "teste");
        Assert.Equal("Fanático", r.Title);
    }

    [Fact]
    public void Near_immortal_is_grand_master()
    {
        var r = RankingCalculator.Calculate(9500, 100, 10, 2, "teste");
        Assert.Equal("Grão Mestre", r.Title);
        Assert.Equal("Imortal", r.NextTitle);
        Assert.True(r.RemainingHours > 0);
        Assert.True(r.ProgressToImmortal > 90);
    }

    [Fact]
    public void Above_immortal_stabilizes_with_excess_xp()
    {
        var r = RankingCalculator.Calculate(12_000, 100, 10, 2, "teste");
        Assert.Equal("Imortal", r.Title);
        Assert.True(r.IsImmortal);
        Assert.Equal(100, r.ProgressInRanking);
        Assert.Equal(100, r.ProgressToImmortal);
        Assert.Null(r.NextTitle);
        Assert.Equal(0, r.RemainingXp);
        Assert.Equal(0, r.RemainingHours);
        Assert.Equal(200_000, r.ExcessXp);
    }

    [Fact]
    public void Threshold_zero_and_immortal_match_extremes()
    {
        Assert.Equal(0, RankingCalculator.MinimumHoursThreshold(0, 10_000, 2));
        Assert.Equal(10_000, RankingCalculator.MinimumHoursThreshold(13, 10_000, 2));
    }

    [Fact]
    public void Higher_curve_delays_intermediate_rankings()
    {
        var p1 = RankingCalculator.MinimumHoursThreshold(7, 10_000, 1);
        var p2 = RankingCalculator.MinimumHoursThreshold(7, 10_000, 2);
        var p3 = RankingCalculator.MinimumHoursThreshold(7, 10_000, 3);

        Assert.True(p3 < p2);
        Assert.True(p2 < p1);
        Assert.True(p1 < 10_000);
    }

    [Fact]
    public void Attaches_date_and_hour_when_each_ranking_is_reached()
    {
        var ranking = RankingCalculator.Calculate(5, 100, 0.013, 1, "teste");
        var workedDates = new[]
        {
            new DateOnly(2024, 1, 2),
            new DateOnly(2024, 1, 3),
            new DateOnly(2024, 1, 4),
            new DateOnly(2024, 1, 5),
            new DateOnly(2024, 1, 8)
        };

        var stamped = RankingAchievement.AttachDates(
            ranking,
            workedDates,
            dailyHours: 8,
            startDate: new DateOnly(2024, 1, 1));

        Assert.Equal(new DateTime(2024, 1, 1, 8, 0, 0), stamped.Table[0].AchievedAt);
        Assert.Equal(new DateTime(2024, 1, 2, 16, 0, 0), stamped.Table[1].AchievedAt);
        Assert.Equal(new DateTime(2024, 1, 8, 16, 0, 0), stamped.Table[5].AchievedAt);
        Assert.Null(stamped.Table[6].AchievedAt);
        Assert.Null(stamped.Table[13].AchievedAt);
    }
}
