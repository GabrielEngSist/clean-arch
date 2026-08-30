using Dev.Time.Tracker.Application.CalculateHours;
using Dev.Time.Tracker.Application.Common.Interfaces;
using Dev.Time.Tracker.Domain.Calendar;

namespace Dev.Time.Tracker.UnitTests;

public class HandlerTests
{
    [Fact]
    public async Task Lists_missing_variables_without_inventing_values()
    {
        var handler = new CalculateHoursHandler(new EmptyHolidayCatalog());

        var result = await handler.Handle(new CalculateHoursQuery
        {
            StartDate = new DateOnly(2024, 1, 1),
            EndDate = new DateOnly(2024, 1, 31),
            Weekdays = "seg-sex",
            DailyHours = 8
        }, CancellationToken.None);

        Assert.Contains(result.MissingVariables, v => v.Name == "Local de trabalho");
        Assert.Contains(result.MissingVariables, v => v.Name == "Percentual produtivo");
        Assert.Contains(result.MissingVariables, v => v.Name == "Horas extras");
        Assert.Contains(result.MissingVariables, v => v.Name == "Férias");
        Assert.Null(result.Totals.TotalOvertimeHours);
        Assert.Null(result.Totals.TotalProductiveHours);
        Assert.True(result.Totals.TotalRegularHours > 0);
        Assert.NotNull(result.Ranking);
        Assert.Equal(new DateTime(2024, 1, 1, 8, 0, 0), result.Ranking!.Table[0].AchievedAt);
        Assert.NotNull(result.Ranking.Table[result.Ranking.Index].AchievedAt);
    }

    [Fact]
    public async Task Rejects_inverted_dates()
    {
        var handler = new CalculateHoursHandler(new EmptyHolidayCatalog());

        await Assert.ThrowsAsync<ArgumentException>(() => handler.Handle(new CalculateHoursQuery
        {
            StartDate = new DateOnly(2024, 12, 31),
            EndDate = new DateOnly(2024, 1, 1)
        }, CancellationToken.None));
    }

    private sealed class EmptyHolidayCatalog : IHolidayCatalog
    {
        public Task<HolidayQueryResult> QueryAsync(
            Domain.Location.Workplace? workplace,
            DateOnly start,
            DateOnly end,
            bool includeOptionalHolidays,
            IReadOnlyList<Holiday> extras,
            CancellationToken cancellationToken)
            => Task.FromResult(new HolidayQueryResult([], [], false, false, false));
    }
}
