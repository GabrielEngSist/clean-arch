using Dev.Time.Tracker.Domain.Heroes;

namespace Dev.Time.Tracker.Application.Common.Interfaces;

public interface IHeroStore
{
    Task<Hero?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<Hero?> GetBySubjectAsync(string subject, CancellationToken cancellationToken);
    Task<Hero?> GetByExternalIdAsync(string heroExternalId, CancellationToken cancellationToken);
    Task SaveAsync(Hero hero, CancellationToken cancellationToken);
    Task<IReadOnlyList<Hero>> ListByIdsAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken);
}
