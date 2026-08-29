using Dev.Time.Tracker.Domain.WorkSchedule;
using Dev.Time.Tracker.Domain.Location;

namespace Dev.Time.Tracker.UnitTests;

public class ParserTests
{
    [Fact]
    public void Parses_monday_through_friday_schedule()
    {
        var days = WeekdaysParser.Parse("seg a sex", null);

        Assert.NotNull(days);
        Assert.Equal(5, days.Count);
        Assert.Contains(DayOfWeek.Monday, days);
        Assert.Contains(DayOfWeek.Friday, days);
        Assert.DoesNotContain(DayOfWeek.Saturday, days);
    }

    [Fact]
    public void Parses_weekdays_alias()
    {
        var days = WeekdaysParser.Parse("dias úteis", null);
        Assert.Equal(5, days!.Count);
    }

    [Fact]
    public void Parses_brazilian_location()
    {
        var result = WorkplaceParser.Parse("São Paulo, SP, Brasil", null, null, null);

        Assert.NotNull(result.Workplace);
        Assert.Equal("BR", result.Workplace.CountryCode);
        Assert.Equal("SP", result.Workplace.StateCode);
        Assert.Equal("São Paulo", result.Workplace.City);
    }
}
