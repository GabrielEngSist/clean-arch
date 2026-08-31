using Dev.Time.Tracker.Domain.Progression;

namespace Dev.Time.Tracker.Application.Common.Interfaces;

public interface IProgressionCatalog
{
    Task<JobClass?> GetJobAsync(Guid id, CancellationToken cancellationToken);
    Task<JobClass?> GetJobBySlugAsync(string slug, CancellationToken cancellationToken);
    Task<IReadOnlyList<JobClass>> ListJobsAsync(CancellationToken cancellationToken);
    Task<Archetype?> GetArchetypeAsync(Guid id, CancellationToken cancellationToken);
    Task<Archetype?> GetArchetypeBySlugAsync(string slug, CancellationToken cancellationToken);
    Task<IReadOnlyList<Archetype>> ListArchetypesAsync(CancellationToken cancellationToken);
}
