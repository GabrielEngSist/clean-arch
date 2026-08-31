namespace Dev.Time.Tracker.Domain.World;

public sealed class Party
{
    public Guid Id { get; init; }
    public Guid GuildId { get; init; }
    public required string Name { get; set; }
    public double SharedXp { get; set; }
}
