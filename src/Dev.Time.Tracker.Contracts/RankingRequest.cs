namespace Dev.Time.Tracker.Contracts;

public sealed class RankingRequest
{
    public double PlayedHours { get; set; }
    public double? XpPerHour { get; set; }
    public double? N { get; set; }
    public double? P { get; set; }
    public string? HoursSource { get; set; }
}

