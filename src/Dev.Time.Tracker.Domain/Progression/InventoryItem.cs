namespace Dev.Time.Tracker.Domain.Progression;

public enum CertificateReviewStatus
{
    PendingLeader,
    PendingHr,
    Approved,
    Rejected
}

public sealed class InventoryItem
{
    public Guid Id { get; init; }
    public Guid HeroId { get; init; }
    public required string Name { get; init; }
    public required string Kind { get; init; }
    public DateOnly? EarnedOn { get; init; }
    public string? Issuer { get; init; }
    public CertificateReviewStatus ReviewStatus { get; set; } = CertificateReviewStatus.Approved;
    public Guid? LeaderReviewedByHeroId { get; set; }
    public Guid? HrReviewedByHeroId { get; set; }
}
