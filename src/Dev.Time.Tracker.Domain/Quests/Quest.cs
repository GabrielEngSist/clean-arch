namespace Dev.Time.Tracker.Domain.Quests;

public sealed class Quest
{
    public Guid Id { get; init; }
    public Guid QuestTypeId { get; init; }
    public Guid? HeroId { get; set; }
    public Guid? PartyId { get; set; }
    public QuestKind Kind { get; set; }
    public int Difficulty { get; set; } = 1;
    public QuestStatus Status { get; set; } = QuestStatus.Open;
    public Guid? ParentQuestId { get; set; }
    public required string Source { get; init; }
    public required string ExternalId { get; init; }
    public DateTimeOffset OccurredAt { get; set; }
}
