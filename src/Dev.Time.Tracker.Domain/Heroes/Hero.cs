using Dev.Time.Tracker.Domain.Progression;

namespace Dev.Time.Tracker.Domain.Heroes;

public sealed class Hero
{
    public Guid Id { get; init; }
    public required string DisplayName { get; set; }
    public required string Subject { get; init; }
    public string? Email { get; set; }
    public string? Handle { get; set; }
    public Guid JobClassId { get; set; }
    public Guid ArchetypeId { get; init; }
    public Guid? ActiveServerId { get; set; }
    public HeroAttributes Attributes { get; set; } = HeroAttributes.Zero;
    public DateTimeOffset CreatedAt { get; init; }
}
