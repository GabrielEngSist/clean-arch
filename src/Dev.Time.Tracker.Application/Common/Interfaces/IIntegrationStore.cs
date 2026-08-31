using Dev.Time.Tracker.Domain.World;

namespace Dev.Time.Tracker.Application.Common.Interfaces;

public interface IIntegrationStore
{
    Task<Integration?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<Integration>> ListByServerAsync(Guid serverId, CancellationToken cancellationToken);
    Task<IReadOnlyList<Integration>> ListByPrefixAsync(string keyPrefix, CancellationToken cancellationToken);
    Task<Integration?> GetByServerAndSlugAsync(Guid serverId, string sourceSlug, CancellationToken cancellationToken);
    Task SaveAsync(Integration integration, CancellationToken cancellationToken);
}
