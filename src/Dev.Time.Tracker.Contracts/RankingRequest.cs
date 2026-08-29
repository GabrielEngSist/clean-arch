namespace Dev.Time.Tracker.Contracts;

public sealed class RankingRequest
{
    public double HorasJogadas { get; set; }
    public double? XpPorHora { get; set; }
    public double? N { get; set; }
    public double? P { get; set; }
    public string? OrigemDasHoras { get; set; }
}

