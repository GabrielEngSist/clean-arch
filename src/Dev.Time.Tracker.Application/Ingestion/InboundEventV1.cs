using Dev.Time.Tracker.Domain.Experience;
using Dev.Time.Tracker.Domain.World;

namespace Dev.Time.Tracker.Application.Ingestion;

public sealed record InboundEventV1
{
    public string Schema { get; init; } = "devtracker.event.v1";
    public required string Source { get; init; }
    public required string ExternalId { get; init; }
    public required string HeroExternalId { get; init; }
    public required string QuestType { get; init; }
    public string? Kind { get; init; }
    public int Difficulty { get; init; } = 1;
    public required string Status { get; init; }
    public string? ParentExternalId { get; init; }
    public DateTimeOffset OccurredAt { get; init; } = DateTimeOffset.UtcNow;
    public AttributeHint? AttributesHint { get; init; }
}

public sealed record AttributeHint(
    int Charisma = 0,
    int Strength = 0,
    int Agility = 0,
    int Intelligence = 0,
    int Stamina = 0);

public interface IInboundEventParser
{
    bool TryParseEvent(string json, out InboundEventV1? parsed, out string? error);
}

public interface IWebhookAuthenticator
{
    Task<Integration?> AuthenticateAsync(
        Guid integrationId,
        string? authorizationHeader,
        string? signatureHeader,
        string rawBody,
        CancellationToken cancellationToken);

    Task<Integration?> AuthenticateBearerAsync(string? authorizationHeader, CancellationToken cancellationToken);
}

public interface IHoursXpCalculator
{
    HoursXpResult Calculate(double hours, double? xpPerHour);
}

public sealed record HoursXpResult(double Hours, double TotalXp, string Title, int RankIndex);

public interface IMentorshipXpPolicy
{
    double DailyCap { get; }
    double ForQuest(XpSource questSource, bool isBoss, bool classChanged);
}

public interface IIssueTrackerPort
{
    Task<InboundEventV1?> TryMapAsync(string source, string payload, CancellationToken cancellationToken);
}

public interface IGitHostPort
{
    Task<InboundEventV1?> TryMapAsync(string source, string payload, CancellationToken cancellationToken);
}

public interface IQualityGatePort
{
    Task<InboundEventV1?> TryMapAsync(string source, string payload, CancellationToken cancellationToken);
}
