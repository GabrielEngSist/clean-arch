using Dev.Time.Tracker.Domain.Progression;

namespace Dev.Time.Tracker.Application.Common.Interfaces;

public interface IInventoryStore
{
    Task<InventoryItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<InventoryItem>> ListByHeroAsync(Guid heroId, CancellationToken cancellationToken);
    Task<IReadOnlyList<InventoryItem>> ListByHeroIdsAsync(IReadOnlyList<Guid> heroIds, CancellationToken cancellationToken);
    Task SaveAsync(InventoryItem item, CancellationToken cancellationToken);
}
