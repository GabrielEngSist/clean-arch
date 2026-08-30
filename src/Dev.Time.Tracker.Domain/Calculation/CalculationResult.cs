using Dev.Time.Tracker.Domain.Calendar;

namespace Dev.Time.Tracker.Domain.Calculation;

public sealed record CalculationStep(
    int Number,
    string Title,
    string Description,
    decimal? Value,
    string? Unit,
    IReadOnlyList<string> Details);

public sealed record AnnualSummary(
    int Year,
    int CalendarDays,
    int PossibleWorkdays,
    int HolidaysOnWorkdays,
    int VacationDays,
    int LeaveDays,
    int WorkedDays,
    decimal? RegularHours);

public sealed record DeductedHoliday(
    DateOnly Date,
    string Name,
    HolidayScope Scope,
    bool FellOnWorkday,
    bool Optional);

public sealed record CalculationTotals(
    int TotalCalendarDays,
    int TotalPossibleWorkdays,
    int TotalDaysActuallyWorked,
    decimal? TotalRegularHours,
    decimal? TotalOvertimeHours,
    decimal? TotalGrossHours,
    decimal? TotalProductiveHours,
    decimal? TotalPrimaryActivityHours);

public sealed record CalculationResult
{
    public required CalculationParameters Parameters { get; init; }
    public required CalculationTotals Totals { get; init; }
    public required IReadOnlyList<CalculationStep> Steps { get; init; }
    public required IReadOnlyList<AnnualSummary> ByYear { get; init; }
    public required IReadOnlyList<DeductedHoliday> Holidays { get; init; }
    public required IReadOnlyList<MissingVariable> MissingVariables { get; init; }
    public required IReadOnlyList<string> Warnings { get; init; }
    public required string Report { get; init; }
    public decimal ProportionalCalendarVacationDays { get; init; }
    public decimal EstimatedWorkdayVacationDays { get; init; }
    public bool VacationByEstimate { get; init; }
    public decimal MonthFraction { get; init; }
    public decimal WorkedWeekFraction { get; init; }
    public Ranking.RankingResult? Ranking { get; init; }
    public IReadOnlyList<DateOnly> WorkedDates { get; init; } = [];
}
