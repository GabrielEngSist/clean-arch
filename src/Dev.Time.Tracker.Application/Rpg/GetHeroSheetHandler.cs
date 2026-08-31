using Dev.Time.Tracker.Application.Common.Interfaces;
using Dev.Time.Tracker.Domain.Experience;
using Dev.Time.Tracker.Domain.Heroes;
using Dev.Time.Tracker.Domain.Progression;
using Dev.Time.Tracker.Domain.Ranking;
using Dev.Time.Tracker.Domain.World;
using MediatR;

namespace Dev.Time.Tracker.Application.Rpg;

public sealed record GetHeroSheetQuery(Guid HeroId) : IRequest<HeroSheet?>;

public sealed record HeroSheet(
    Hero Hero,
    JobClass Job,
    Archetype Archetype,
    double TotalXp,
    RankingResult Ranking,
    IReadOnlyList<XpEntry> RecentXp,
    IReadOnlyList<InventoryItem> Inventory,
    GameServer? Server,
    Guild? Guild,
    Party? Party,
    bool IsPartyLeader,
    bool IsGuildLeader,
    bool IsServerOwner,
    bool IsModerator);

public sealed class GetHeroSheetHandler : IRequestHandler<GetHeroSheetQuery, HeroSheet?>
{
    private readonly IHeroStore _heroes;
    private readonly IProgressionCatalog _catalog;
    private readonly IXpLedger _ledger;
    private readonly IInventoryStore _inventory;
    private readonly IWorldStore _world;

    public GetHeroSheetHandler(
        IHeroStore heroes,
        IProgressionCatalog catalog,
        IXpLedger ledger,
        IInventoryStore inventory,
        IWorldStore world)
    {
        _heroes = heroes;
        _catalog = catalog;
        _ledger = ledger;
        _inventory = inventory;
        _world = world;
    }

    public async Task<HeroSheet?> Handle(GetHeroSheetQuery request, CancellationToken cancellationToken)
    {
        var hero = await _heroes.GetByIdAsync(request.HeroId, cancellationToken);
        if (hero is null)
        {
            return null;
        }

        var job = await _catalog.GetJobAsync(hero.JobClassId, cancellationToken)
                  ?? throw new InvalidOperationException("Classe do herói não encontrada.");
        var archetype = await _catalog.GetArchetypeAsync(hero.ArchetypeId, cancellationToken)
                        ?? throw new InvalidOperationException("Arquétipo do herói não encontrado.");
        var totalXp = await _ledger.SumByHeroAsync(hero.Id, cancellationToken);
        var hoursEquivalent = totalXp / RankingCalculator.DefaultXpPerHour;
        var ranking = RankingCalculator.Calculate(
            hoursEquivalent,
            RankingCalculator.DefaultXpPerHour,
            RankingCalculator.DefaultN,
            RankingCalculator.DefaultP,
            "ledger de XP");
        var recent = await _ledger.ListByHeroAsync(hero.Id, cancellationToken);
        var items = await _inventory.ListByHeroAsync(hero.Id, cancellationToken);

        GameServer? server = null;
        Guild? guild = null;
        Party? party = null;
        var isPartyLeader = false;
        var isGuildLeader = false;
        var isServerOwner = false;
        if (hero.ActiveServerId is not null)
        {
            server = await _world.GetServerAsync(hero.ActiveServerId.Value, cancellationToken);
            isServerOwner = server?.OwnerHeroId == hero.Id;
            var membership = await _world.GetMembershipAsync(hero.Id, hero.ActiveServerId.Value, cancellationToken);
            if (membership?.GuildId is not null)
            {
                guild = await _world.GetGuildAsync(membership.GuildId.Value, cancellationToken);
            }

            if (membership?.PartyId is not null)
            {
                party = await _world.GetPartyAsync(membership.PartyId.Value, cancellationToken);
            }

            isPartyLeader = membership?.IsPartyLeader ?? false;
            isGuildLeader = membership?.IsGuildLeader ?? false;
            var isModerator = membership?.IsModerator == true || isServerOwner;
            return new HeroSheet(hero, job, archetype, totalXp, ranking, recent.Take(20).ToList(), items, server, guild, party, isPartyLeader, isGuildLeader, isServerOwner, isModerator);
        }

        return new HeroSheet(hero, job, archetype, totalXp, ranking, recent.Take(20).ToList(), items, server, guild, party, isPartyLeader, isGuildLeader, isServerOwner, false);
    }
}
