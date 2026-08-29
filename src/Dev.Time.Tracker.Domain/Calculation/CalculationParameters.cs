using Dev.Time.Tracker.Domain.Calendar;
using Dev.Time.Tracker.Domain.WorkSchedule;
using Dev.Time.Tracker.Domain.Location;

namespace Dev.Time.Tracker.Domain.Calculation;

public sealed class CalculationParameters
{
    public required DateOnly StartDate { get; init; }
    public required DateOnly EndDate { get; init; }
    public Workplace? Workplace { get; init; }
    public decimal? DailyHours { get; init; }
    public IReadOnlySet<DayOfWeek>? WorkDays { get; init; }
    public decimal? ProductivityPercent { get; init; }
    public decimal? PrimaryActivityPercent { get; init; }
    public decimal? OvertimeHours { get; init; }
    public OvertimePeriodicity? OvertimePeriodicity { get; init; }
    public decimal? VacationDaysPerYear { get; init; }
    public IReadOnlyList<AbsencePeriod> VacationPeriods { get; init; } = [];
    public IReadOnlyList<AbsencePeriod> LeavePeriods { get; init; } = [];
    public IReadOnlyList<Holiday> Holidays { get; init; } = [];
    public IReadOnlyList<MissingVariable> MissingVariables { get; init; } = [];
    public IReadOnlyList<string> Warnings { get; init; } = [];
}
