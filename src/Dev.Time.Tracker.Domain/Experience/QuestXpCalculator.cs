using Dev.Time.Tracker.Domain.Progression;
using Dev.Time.Tracker.Domain.Quests;

namespace Dev.Time.Tracker.Domain.Experience;

public static class QuestXpCalculator
{
    public static double Compute(QuestType type, int difficulty, Archetype archetype)
    {
        var level = Math.Max(1, difficulty);
        var weight = archetype.QuestXpWeight <= 0 ? 1 : archetype.QuestXpWeight;
        return Math.Round(type.BaseXp * level * weight, 2);
    }

    public static double RaidBonus(double bossXp, int completedAdds) =>
        Math.Round(bossXp * 0.15d * Math.Max(0, completedAdds), 2);

    public static string IdempotencyKey(string source, string externalId, string status) =>
        $"{source.Trim().ToLowerInvariant()}:{externalId.Trim()}:{status.Trim().ToLowerInvariant()}";
}
