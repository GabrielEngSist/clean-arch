namespace Dev.Time.Tracker.Contracts;

public sealed class PeriodRequest
{
    public DateOnly Start { get; set; }
    public DateOnly End { get; set; }
    public string? Reason { get; set; }
}

public sealed class HolidayRequest
{
    public DateOnly Date { get; set; }
    public string Name { get; set; } = "Feriado informado";
}

public sealed class CalculateHoursRequest
{
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string? Location { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Country { get; set; }
    public decimal? DailyHours { get; set; }
    public string? Weekdays { get; set; }
    public List<string>? WeekdayList { get; set; }
    public decimal? ProductivityPercent { get; set; }
    public decimal? PrimaryActivityPercent { get; set; }
    public decimal? OvertimeHours { get; set; }
    public string? OvertimePeriodicity { get; set; }
    public decimal? VacationDaysPerYear { get; set; }
    public List<PeriodRequest>? VacationPeriods { get; set; }
    public List<PeriodRequest>? LeavePeriods { get; set; }
    public bool IncludeOptionalHolidays { get; set; } = true;
    public List<HolidayRequest>? AdditionalHolidays { get; set; }
    public decimal? RankingN { get; set; }
    public decimal? RankingP { get; set; }
    public decimal? XpPerHour { get; set; }
}
