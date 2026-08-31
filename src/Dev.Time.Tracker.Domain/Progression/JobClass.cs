namespace Dev.Time.Tracker.Domain.Progression;

public sealed class JobClass
{
    public Guid Id { get; init; }
    public required string Slug { get; init; }
    public required string Name { get; init; }
    public int LadderOrder { get; init; }
    public Guid? EvolvesToId { get; init; }
}
