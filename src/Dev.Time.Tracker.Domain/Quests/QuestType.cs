using Dev.Time.Tracker.Domain.Progression;

namespace Dev.Time.Tracker.Domain.Quests;

public sealed class QuestType
{
    public Guid Id { get; init; }
    public required string Slug { get; init; }
    public required string Name { get; init; }
    public QuestKind DefaultKind { get; init; }
    public double BaseXp { get; init; }
    public HeroAttributes AttributeHint { get; set; } = HeroAttributes.Zero;
}
