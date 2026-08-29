namespace Dev.Time.Tracker.Domain.Calendar;

public sealed record Holiday(
    DateOnly Date,
    string Name,
    HolidayScope Scope,
    string? StateCode = null,
    string? City = null,
    bool Optional = false);
