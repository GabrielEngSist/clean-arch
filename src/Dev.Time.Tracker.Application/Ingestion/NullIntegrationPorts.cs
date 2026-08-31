using Dev.Time.Tracker.Application.Ingestion;

namespace Dev.Time.Tracker.Application.Ingestion;

public sealed class NullIssueTrackerPort : IIssueTrackerPort
{
    public Task<InboundEventV1?> TryMapAsync(string source, string payload, CancellationToken cancellationToken) =>
        Task.FromResult<InboundEventV1?>(null);
}

public sealed class NullGitHostPort : IGitHostPort
{
    public Task<InboundEventV1?> TryMapAsync(string source, string payload, CancellationToken cancellationToken) =>
        Task.FromResult<InboundEventV1?>(null);
}

public sealed class NullQualityGatePort : IQualityGatePort
{
    public Task<InboundEventV1?> TryMapAsync(string source, string payload, CancellationToken cancellationToken) =>
        Task.FromResult<InboundEventV1?>(null);
}
