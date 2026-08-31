using Dev.Time.Tracker.Domain.Experience;

namespace Dev.Time.Tracker.Application.Common.Interfaces;

public interface IXpLedger
{
    Task<bool> ExistsAsync(string idempotencyKey, CancellationToken cancellationToken);
    Task AppendAsync(XpEntry entry, CancellationToken cancellationToken);
    Task<IReadOnlyList<XpEntry>> ListByHeroAsync(Guid heroId, CancellationToken cancellationToken);
    Task<double> SumByHeroAsync(Guid heroId, CancellationToken cancellationToken);
    Task<double> MentorshipTodayAsync(Guid heroId, DateTimeOffset utcNow, CancellationToken cancellationToken);
}
