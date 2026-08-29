using Dev.Time.Tracker.Domain.Calculation;
using MediatR;

namespace Dev.Time.Tracker.Application.CalculateHours;

public sealed class PeriodInput
{
    public DateOnly Start { get; init; }
    public DateOnly End { get; init; }
    public string? Reason { get; init; }
}

public sealed class HolidayInput
{
    public DateOnly Date { get; init; }
    public string Name { get; init; } = "Feriado informado";
}

public sealed class CalculateHoursQuery : IRequest<CalculationResult>
{
    public DateOnly? StartDate { get; init; }
    public DateOnly? EndDate { get; init; }
    public string? Location { get; init; }
    public string? City { get; init; }
    public string? State { get; init; }
    public string? Country { get; init; }
    public decimal? DailyHours { get; init; }
    public string? Weekdays { get; init; }
    public IReadOnlyList<string>? WeekdayList { get; init; }
    public decimal? ProductivityPercent { get; init; }
    public decimal? PrimaryActivityPercent { get; init; }
    public decimal? OvertimeHours { get; init; }
    public string? OvertimePeriodicity { get; init; }
    public decimal? VacationDaysPerYear { get; init; }
    public IReadOnlyList<PeriodInput>? VacationPeriods { get; init; }
    public IReadOnlyList<PeriodInput>? LeavePeriods { get; init; }
    public bool IncludeOptionalHolidays { get; init; } = true;
    public IReadOnlyList<HolidayInput>? AdditionalHolidays { get; init; }
    public decimal? RankingN { get; init; }
    public decimal? RankingP { get; init; }
    public decimal? XpPerHour { get; init; }
}
