namespace Dev.Time.Tracker.Domain.World;

public sealed class Membership
{
    public Guid Id { get; init; }
    public Guid HeroId { get; init; }
    public Guid ServerId { get; init; }
    public Guid? GuildId { get; set; }
    public Guid? PartyId { get; set; }
    public bool IsPartyLeader { get; set; }
    public bool IsGuildLeader { get; set; }
    public bool IsModerator { get; set; }
}
