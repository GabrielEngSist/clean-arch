using Dev.Time.Tracker.Domain.Calendar;
using Dev.Time.Tracker.Domain.Calculation;
using Dev.Time.Tracker.Domain.WorkSchedule;

namespace Dev.Time.Tracker.UnitTests;

public class HoursCalculatorTests
{
    private static readonly HashSet<DayOfWeek> MondayThroughFriday =
    [
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday
    ];

    [Fact]
    public void Deducts_state_holiday_on_sao_paulo_workday()
    {
        var result = HoursCalculator.Calculate(new CalculationParameters
        {
            StartDate = new DateOnly(2024, 7, 8),
            EndDate = new DateOnly(2024, 7, 12),
            DailyHours = 8,
            WorkDays = MondayThroughFriday,
            ProductivityPercent = 70,
            PrimaryActivityPercent = 80,
            Holidays = BrazilCalendar.Get(2024, "SP", "São Paulo", includeOptionalHolidays: false)
        });

        Assert.Equal(5, result.Totals.TotalCalendarDays);
        Assert.Equal(5, result.Totals.TotalPossibleWorkdays);
        Assert.Equal(4, result.Totals.TotalDaysActuallyWorked);
        Assert.Equal(32m, result.Totals.TotalRegularHours);
        Assert.Equal(32m, result.Totals.TotalGrossHours);
        Assert.Equal(22.4m, result.Totals.TotalProductiveHours);
        Assert.Equal(17.92m, result.Totals.TotalPrimaryActivityHours);
        Assert.Equal(
            [new DateOnly(2024, 7, 8), new DateOnly(2024, 7, 10), new DateOnly(2024, 7, 11), new DateOnly(2024, 7, 12)],
            result.WorkedDates);
        Assert.Contains(result.Holidays, f => f.Date == new DateOnly(2024, 7, 9) && f.FellOnWorkday);
    }

    [Fact]
    public void Does_not_deduct_independence_day_on_saturday()
    {
        var result = HoursCalculator.Calculate(new CalculationParameters
        {
            StartDate = new DateOnly(2024, 9, 6),
            EndDate = new DateOnly(2024, 9, 9),
            DailyHours = 8,
            WorkDays = MondayThroughFriday,
            Holidays = BrazilCalendar.Get(2024, "SP", "São Paulo", false)
        });

        Assert.Equal(2, result.Totals.TotalPossibleWorkdays);
        Assert.Equal(2, result.Totals.TotalDaysActuallyWorked);
        Assert.Contains(result.Holidays, f => f.Date == new DateOnly(2024, 9, 7) && !f.FellOnWorkday);
    }

    [Fact]
    public void Carnival_optional_holidays_are_optional()
    {
        var withOptional = HoursCalculator.Calculate(new CalculationParameters
        {
            StartDate = new DateOnly(2024, 2, 12),
            EndDate = new DateOnly(2024, 2, 13),
            DailyHours = 8,
            WorkDays = MondayThroughFriday,
            Holidays = BrazilCalendar.Get(2024, "SP", "São Paulo", true)
        });

        var withoutOptional = HoursCalculator.Calculate(new CalculationParameters
        {
            StartDate = new DateOnly(2024, 2, 12),
            EndDate = new DateOnly(2024, 2, 13),
            DailyHours = 8,
            WorkDays = MondayThroughFriday,
            Holidays = BrazilCalendar.Get(2024, "SP", "São Paulo", false)
        });

        Assert.Equal(0, withOptional.Totals.TotalDaysActuallyWorked);
        Assert.Equal(2, withoutOptional.Totals.TotalDaysActuallyWorked);
    }

    [Fact]
    public void Full_year_vacation_uses_full_quota()
    {
        var entitlement = HoursCalculator.CalculateProportionalVacation(
            new DateOnly(2024, 1, 1),
            new DateOnly(2024, 12, 31),
            30);

        Assert.Equal(30m, entitlement);
    }

    [Fact]
    public void Proportional_vacation_in_non_leap_year()
    {
        var entitlement = HoursCalculator.CalculateProportionalVacation(
            new DateOnly(2023, 1, 1),
            new DateOnly(2023, 6, 30),
            30);

        Assert.Equal(14.8767m, entitlement);
    }

    [Fact]
    public void Weekly_overtime_uses_days_actually_worked()
    {
        var result = HoursCalculator.Calculate(new CalculationParameters
        {
            StartDate = new DateOnly(2024, 7, 8),
            EndDate = new DateOnly(2024, 7, 12),
            DailyHours = 8,
            WorkDays = MondayThroughFriday,
            OvertimeHours = 2,
            OvertimePeriodicity = OvertimePeriodicity.Week,
            Holidays = BrazilCalendar.Get(2024, "SP", "São Paulo", false)
        });

        Assert.Equal(4, result.Totals.TotalDaysActuallyWorked);
        Assert.Equal(1.6m, result.Totals.TotalOvertimeHours);
        Assert.Equal(33.6m, result.Totals.TotalGrossHours);
    }

    [Fact]
    public void Does_not_invent_hours_when_daily_hours_missing()
    {
        var result = HoursCalculator.Calculate(new CalculationParameters
        {
            StartDate = new DateOnly(2024, 1, 2),
            EndDate = new DateOnly(2024, 1, 2),
            WorkDays = MondayThroughFriday,
            MissingVariables =
            [
                new MissingVariable("Horas diárias", "não informada", null, "D × H")
            ]
        });

        Assert.Equal(1, result.Totals.TotalDaysActuallyWorked);
        Assert.Null(result.Totals.TotalRegularHours);
        Assert.Contains("não calculado", result.Report, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Full_january_fraction_is_one_month()
    {
        var fraction = HoursCalculator.MonthFraction(
            new DateOnly(2024, 1, 1),
            new DateOnly(2024, 1, 31));

        Assert.Equal(1m, fraction);
    }

    [Fact]
    public void Sao_paulo_anniversary_falls_on_workday_in_2024()
    {
        var holidays = BrazilCalendar.Get(2024, "SP", "São Paulo", false);
        Assert.Contains(holidays, f => f.Date == new DateOnly(2024, 1, 25) && f.Scope == HolidayScope.Municipal);
        Assert.Contains(holidays, f => f.Date == new DateOnly(2024, 11, 20) && f.Scope == HolidayScope.National);
    }
}
