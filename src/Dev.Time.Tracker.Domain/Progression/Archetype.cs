namespace Dev.Time.Tracker.Domain.Progression;

public enum ArchetypeKind
{
    Barbarian,
    Paladin,
    Mage,
    Druid,
    Monk,
    Assassin
}

public sealed class Archetype
{
    public Guid Id { get; init; }
    public required string Slug { get; init; }
    public required string Name { get; init; }
    public required string Description { get; init; }
    public ArchetypeKind Kind { get; init; }
    public double QuestXpWeight { get; init; } = 1;
}
