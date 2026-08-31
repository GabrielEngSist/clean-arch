using Dev.Time.Tracker.Application.Common.Interfaces;
using Dev.Time.Tracker.Application.Ingestion;
using Dev.Time.Tracker.Domain.Experience;
using Dev.Time.Tracker.Domain.Progression;
using Dev.Time.Tracker.Domain.Quests;

using MediatR;

namespace Dev.Time.Tracker.Application.Rpg;

public sealed record GetCatalogQuery : IRequest<RpgCatalog>;

public sealed record RpgCatalog(
    IReadOnlyList<JobClass> Jobs,
    IReadOnlyList<Archetype> Archetypes,
    IReadOnlyList<QuestType> QuestTypes);

public sealed class GetCatalogHandler : IRequestHandler<GetCatalogQuery, RpgCatalog>
{
    private readonly IProgressionCatalog _catalog;
    private readonly IQuestStore _quests;

    public GetCatalogHandler(IProgressionCatalog catalog, IQuestStore quests)
    {
        _catalog = catalog;
        _quests = quests;
    }

    public async Task<RpgCatalog> Handle(GetCatalogQuery request, CancellationToken cancellationToken) =>
        new(
            await _catalog.ListJobsAsync(cancellationToken),
            await _catalog.ListArchetypesAsync(cancellationToken),
            await _quests.ListTypesAsync(cancellationToken));
}

public sealed record CreateQuestTypeCommand(
    string Slug,
    string Name,
    QuestKind Kind,
    double BaseXp,
    HeroAttributes AttributeHint) : IRequest<QuestType>;

public sealed class CreateQuestTypeHandler : IRequestHandler<CreateQuestTypeCommand, QuestType>
{
    private readonly IQuestStore _quests;

    public CreateQuestTypeHandler(IQuestStore quests) => _quests = quests;

    public async Task<QuestType> Handle(CreateQuestTypeCommand request, CancellationToken cancellationToken)
    {
        var slug = request.Slug.Trim().ToLowerInvariant();
        var existing = await _quests.GetTypeBySlugAsync(slug, cancellationToken);
        if (existing is not null)
        {
            throw new ArgumentException($"Tipo de quest '{slug}' já existe.");
        }

        if (request.BaseXp <= 0)
        {
            throw new ArgumentException("BaseXp deve ser maior que zero.");
        }

        var type = new QuestType
        {
            Id = Guid.CreateVersion7(),
            Slug = slug,
            Name = request.Name.Trim(),
            DefaultKind = request.Kind,
            BaseXp = request.BaseXp,
            AttributeHint = request.AttributeHint
        };
        await _quests.SaveTypeAsync(type, cancellationToken);
        return type;
    }
}

public sealed record AddInventoryItemCommand(
    Guid HeroId,
    string Name,
    string Kind,
    DateOnly? EarnedOn,
    string? Issuer) : IRequest<InventoryItem>;

public sealed class AddInventoryItemHandler : IRequestHandler<AddInventoryItemCommand, InventoryItem>
{
    private readonly IHeroStore _heroes;
    private readonly IInventoryStore _inventory;

    public AddInventoryItemHandler(IHeroStore heroes, IInventoryStore inventory)
    {
        _heroes = heroes;
        _inventory = inventory;
    }

    public async Task<InventoryItem> Handle(AddInventoryItemCommand request, CancellationToken cancellationToken)
    {
        _ = await _heroes.GetByIdAsync(request.HeroId, cancellationToken)
            ?? throw new ArgumentException("Herói não encontrado.");

        var item = new InventoryItem
        {
            Id = Guid.CreateVersion7(),
            HeroId = request.HeroId,
            Name = request.Name.Trim(),
            Kind = string.IsNullOrWhiteSpace(request.Kind) ? "certification" : request.Kind.Trim().ToLowerInvariant(),
            EarnedOn = request.EarnedOn,
            Issuer = request.Issuer,
            ReviewStatus = NeedsReview(request.Kind) ? CertificateReviewStatus.PendingLeader : CertificateReviewStatus.Approved
        };
        await _inventory.SaveAsync(item, cancellationToken);
        return item;
    }

    private static bool NeedsReview(string? kind)
    {
        var value = (kind ?? "certification").Trim().ToLowerInvariant();
        return value is "certification" or "course" or "formation";
    }
}

public sealed record ChangeJobClassCommand(Guid HeroId, string JobSlug) : IRequest<JobClass>;

public sealed class ChangeJobClassHandler : IRequestHandler<ChangeJobClassCommand, JobClass>
{
    private readonly IHeroStore _heroes;
    private readonly IProgressionCatalog _catalog;
    private readonly IXpLedger _ledger;
    private readonly IWorldStore _world;
    private readonly IMentorshipXpPolicy _mentorship;

    public ChangeJobClassHandler(
        IHeroStore heroes,
        IProgressionCatalog catalog,
        IXpLedger ledger,
        IWorldStore world,
        IMentorshipXpPolicy mentorship)
    {
        _heroes = heroes;
        _catalog = catalog;
        _ledger = ledger;
        _world = world;
        _mentorship = mentorship;
    }

    public async Task<JobClass> Handle(ChangeJobClassCommand request, CancellationToken cancellationToken)
    {
        var hero = await _heroes.GetByIdAsync(request.HeroId, cancellationToken)
                   ?? throw new ArgumentException("Herói não encontrado.");
        var job = await _catalog.GetJobBySlugAsync(request.JobSlug, cancellationToken)
                  ?? throw new ArgumentException($"Classe '{request.JobSlug}' não encontrada.");
        if (hero.JobClassId == job.Id)
        {
            return job;
        }

        hero.JobClassId = job.Id;
        await _heroes.SaveAsync(hero, cancellationToken);

        if (hero.ActiveServerId is null)
        {
            return job;
        }

        var award = _mentorship.ForQuest(XpSource.Quest, isBoss: false, classChanged: true);
        var leaders = await _world.ListLeadersOfAsync(hero.Id, hero.ActiveServerId.Value, cancellationToken);
        var key = $"class:{hero.Id:N}:{job.Slug}";
        foreach (var leader in leaders)
        {
            var today = await _ledger.MentorshipTodayAsync(leader.HeroId, DateTimeOffset.UtcNow, cancellationToken);
            var grant = Math.Min(award, Math.Max(0, _mentorship.DailyCap - today));
            if (grant <= 0)
            {
                continue;
            }

            var mentorKey = $"mentorship:{leader.HeroId}:{key}";
            if (await _ledger.ExistsAsync(mentorKey, cancellationToken))
            {
                continue;
            }

            await _ledger.AppendAsync(new XpEntry
            {
                Id = Guid.CreateVersion7(),
                HeroId = leader.HeroId,
                PartyId = leader.PartyId,
                GuildId = leader.GuildId,
                Source = XpSource.Mentorship,
                Amount = grant,
                IdempotencyKey = mentorKey,
                RecordedAt = DateTimeOffset.UtcNow,
                Note = $"evolução de classe → {job.Name}"
            }, cancellationToken);
        }

        return job;
    }
}