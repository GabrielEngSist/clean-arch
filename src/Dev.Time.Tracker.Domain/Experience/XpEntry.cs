namespace Dev.Time.Tracker.Domain.Experience;

public sealed class XpEntry
{
    public Guid Id { get; init; }
    public Guid HeroId { get; init; }
    public Guid? PartyId { get; init; }
    public Guid? GuildId { get; init; }
    public XpSource Source { get; init; }
    public double Amount { get; init; }
    public required string IdempotencyKey { get; init; }
    public Guid? QuestId { get; init; }
    public DateTimeOffset RecordedAt { get; init; }
    public string? Note { get; init; }
}
