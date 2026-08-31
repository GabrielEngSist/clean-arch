namespace Dev.Time.Tracker.Domain.World;

public sealed class GameServer
{
    public Guid Id { get; init; }
    public required string Name { get; set; }
    public required string InviteCode { get; init; }
    public bool IndividualLeaderboardEnabled { get; set; }
    public Guid OwnerHeroId { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}
