namespace Dev.Time.Tracker.Domain.Location;

public sealed record Workplace(
    string? City,
    string? State,
    string? Country,
    string? CountryCode,
    string? StateCode);
