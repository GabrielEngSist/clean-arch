namespace Dev.Time.Tracker.Domain.Calculation;

public sealed record MissingVariable(
    string Name,
    string Description,
    string? Impact,
    string? ParameterizedFormula);
