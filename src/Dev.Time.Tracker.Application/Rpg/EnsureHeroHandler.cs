using Dev.Time.Tracker.Application.Common.Interfaces;
using Dev.Time.Tracker.Domain.Catalog;
using Dev.Time.Tracker.Domain.Heroes;
using MediatR;

namespace Dev.Time.Tracker.Application.Rpg;

public sealed record EnsureHeroCommand(
    string Subject,
    string DisplayName,
    string? Email,
    string? Handle,
    string? JobSlug,
    string? ArchetypeSlug) : IRequest<Hero>;

public sealed class EnsureHeroHandler : IRequestHandler<EnsureHeroCommand, Hero>
{
    private readonly IHeroStore _heroes;
    private readonly IProgressionCatalog _catalog;

    public EnsureHeroHandler(IHeroStore heroes, IProgressionCatalog catalog)
    {
        _heroes = heroes;
        _catalog = catalog;
    }

    public async Task<Hero> Handle(EnsureHeroCommand request, CancellationToken cancellationToken)
    {
        var existing = await _heroes.GetBySubjectAsync(request.Subject, cancellationToken);
        if (existing is not null)
        {
            if (!string.IsNullOrWhiteSpace(request.DisplayName))
            {
                existing.DisplayName = request.DisplayName;
            }

            if (!string.IsNullOrWhiteSpace(request.Email))
            {
                existing.Email = request.Email;
            }

            if (!string.IsNullOrWhiteSpace(request.Handle))
            {
                existing.Handle = request.Handle;
            }

            await _heroes.SaveAsync(existing, cancellationToken);
            return existing;
        }

        var job = await ResolveJobAsync(request.JobSlug, cancellationToken);
        var archetype = await ResolveArchetypeAsync(request.ArchetypeSlug, cancellationToken);

        var hero = new Hero
        {
            Id = Guid.CreateVersion7(),
            DisplayName = string.IsNullOrWhiteSpace(request.DisplayName) ? "Herói" : request.DisplayName.Trim(),
            Subject = request.Subject.Trim(),
            Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim(),
            Handle = string.IsNullOrWhiteSpace(request.Handle) ? null : request.Handle.Trim(),
            JobClassId = job.Id,
            ArchetypeId = archetype.Id,
            CreatedAt = DateTimeOffset.UtcNow
        };

        await _heroes.SaveAsync(hero, cancellationToken);
        return hero;
    }

    private async Task<Domain.Progression.JobClass> ResolveJobAsync(string? slug, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(slug))
        {
            var found = await _catalog.GetJobBySlugAsync(slug, cancellationToken);
            if (found is not null)
            {
                return found;
            }
        }

        return await _catalog.GetJobAsync(WellKnownIds.Jobs.Developer, cancellationToken)
               ?? throw new InvalidOperationException("Catálogo de classes não foi inicializado.");
    }

    private async Task<Domain.Progression.Archetype> ResolveArchetypeAsync(string? slug, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(slug))
        {
            var found = await _catalog.GetArchetypeBySlugAsync(slug, cancellationToken);
            if (found is not null)
            {
                return found;
            }
        }

        return await _catalog.GetArchetypeAsync(WellKnownIds.Archetypes.Barbarian, cancellationToken)
               ?? throw new InvalidOperationException("Catálogo de arquétipos não foi inicializado.");
    }
}
