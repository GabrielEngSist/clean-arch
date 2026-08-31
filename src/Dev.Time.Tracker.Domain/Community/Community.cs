namespace Dev.Time.Tracker.Domain.Community;

public enum GatheringKind
{
    Mandatory,
    Optional
}

public enum GatheringStatus
{
    Open,
    Settled
}

public enum GatheringRole
{
    Organizer,
    Attendee
}

public enum ForumThreadKind
{
    Quest,
    Faq,
    Challenge
}

public enum ForumThreadStatus
{
    Open,
    Solved
}

public enum SocialKind
{
    Tip,
    Feedback,
    Gift,
    Opinion
}

public sealed class GatheringType
{
    public Guid Id { get; init; }
    public Guid? ServerId { get; init; }
    public required string Slug { get; init; }
    public required string Name { get; set; }
    public GatheringKind Kind { get; init; }
    public double AttendanceXp { get; init; }
    public double OrganizerXp { get; init; }
}

public sealed class Gathering
{
    public Guid Id { get; init; }
    public Guid ServerId { get; init; }
    public Guid TypeId { get; init; }
    public required string Title { get; set; }
    public string? Description { get; set; }
    public DateTimeOffset StartsAt { get; set; }
    public Guid CreatedByHeroId { get; init; }
    public GatheringStatus Status { get; set; } = GatheringStatus.Open;
    public DateTimeOffset? SettledAt { get; set; }
}

public sealed class GatheringEnrollment
{
    public Guid Id { get; init; }
    public Guid GatheringId { get; init; }
    public Guid HeroId { get; init; }
    public GatheringRole Role { get; init; }
    public int? Rating { get; set; }
}

public sealed class GatheringChallenge
{
    public Guid Id { get; init; }
    public Guid GatheringId { get; init; }
    public required string Prompt { get; init; }
    public double ExtraXp { get; init; }
}

public sealed class GatheringChallengeAnswer
{
    public Guid Id { get; init; }
    public Guid ChallengeId { get; init; }
    public Guid HeroId { get; init; }
    public required string Body { get; init; }
    public bool Awarded { get; set; }
}

public sealed class ForumThread
{
    public Guid Id { get; init; }
    public Guid ServerId { get; init; }
    public ForumThreadKind Kind { get; init; }
    public required string Title { get; init; }
    public required string Body { get; init; }
    public Guid CreatedByHeroId { get; init; }
    public Guid? RelatedQuestId { get; init; }
    public ForumThreadStatus Status { get; set; } = ForumThreadStatus.Open;
    public Guid? SolvedByHeroId { get; set; }
    public DateTimeOffset CreatedAt { get; init; }
}

public sealed class ForumPost
{
    public Guid Id { get; init; }
    public Guid ThreadId { get; init; }
    public Guid HeroId { get; init; }
    public required string Body { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}

public sealed class SocialNote
{
    public Guid Id { get; init; }
    public Guid ServerId { get; init; }
    public Guid FromHeroId { get; init; }
    public Guid ToHeroId { get; init; }
    public SocialKind Kind { get; init; }
    public required string Message { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}
