namespace Dev.Time.Tracker.Domain.Calculation;

public sealed record AbsencePeriod(DateOnly Start, DateOnly End, string? Reason)
{
    public bool Contains(DateOnly date) => date >= Start && date <= End;

    public int CalendarDays => End.DayNumber - Start.DayNumber + 1;
}
