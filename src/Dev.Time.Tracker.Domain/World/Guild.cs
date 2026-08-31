namespace Dev.Time.Tracker.Domain.World;

public sealed class Guild
{
    public Guid Id { get; init; }
    public Guid ServerId { get; init; }
    public required string Name { get; set; }
    public Guid? ParentGuildId { get; init; }
}
