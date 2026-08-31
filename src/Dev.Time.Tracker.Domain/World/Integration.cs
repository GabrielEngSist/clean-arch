namespace Dev.Time.Tracker.Domain.World;

public sealed class Integration
{
    public Guid Id { get; init; }
    public Guid ServerId { get; init; }
    public Guid? GuildId { get; set; }
    public Guid? PartyId { get; set; }
    public required string Name { get; set; }
    public required string SourceSlug { get; init; }
    public required string KeyPrefix { get; set; }
    public required string KeyHash { get; set; }
    public required string Secret { get; set; }
    public Guid CreatedByHeroId { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? RevokedAt { get; set; }
}
