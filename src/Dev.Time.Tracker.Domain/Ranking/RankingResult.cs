namespace Dev.Time.Tracker.Domain.Ranking;

public static class RankingTitles
{
    public static readonly string[] Names =
    [
        "Iniciante",
        "Novato",
        "Amador",
        "Hobby",
        "Entusiasta",
        "Dedicado",
        "Fanático",
        "Especialista",
        "Prodígio",
        "Campeão",
        "Cérebro",
        "Legend",
        "Grão Mestre",
        "Imortal"
    ];

    public const int Count = 14;
    public const int MaxIndex = 13;
}

public sealed record RankingThreshold(
    int Index,
    string Title,
    double MinimumHours,
    double MinimumXp,
    DateTime? AchievedAt = null);

public sealed record RankingResult
{
    public required double Hours { get; init; }
    public required double XpPerHour { get; init; }
    public required double N { get; init; }
    public required double P { get; init; }
    public required double Hmax { get; init; }
    public required double TotalXp { get; init; }
    public required double ImmortalXp { get; init; }
    public required int Index { get; init; }
    public required string Title { get; init; }
    public required double ProgressInRanking { get; init; }
    public required double ProgressToImmortal { get; init; }
    public required double CurrentRankingXp { get; init; }
    public required double? NextRankingXp { get; init; }
    public required double RemainingXp { get; init; }
    public required double RemainingHours { get; init; }
    public required string? NextTitle { get; init; }
    public required double ExcessXp { get; init; }
    public required bool IsImmortal { get; init; }
    public required string HoursUsedFrom { get; init; }
    public required IReadOnlyList<RankingThreshold> Table { get; init; }
    public required string Report { get; init; }
}
