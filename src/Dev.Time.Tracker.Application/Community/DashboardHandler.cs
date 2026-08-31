using Dev.Time.Tracker.Application.Common;
using Dev.Time.Tracker.Application.Common.Interfaces;
using Dev.Time.Tracker.Domain.Community;
using Dev.Time.Tracker.Domain.Experience;
using Dev.Time.Tracker.Domain.Progression;
using Dev.Time.Tracker.Domain.Quests;
using MediatR;

namespace Dev.Time.Tracker.Application.Community;

public sealed record DashboardTodo(string Kind, string Title, string? Href, string? Detail);

public sealed record DashboardQuest(Guid Id, string Label, string Status, string Source, bool Shared);

public sealed record DashboardHero(Guid Id, string DisplayName, string? JobName, bool IsModerator);

public sealed record DashboardGathering(
    Guid Id,
    string Title,
    string TypeName,
    string Kind,
    string Status,
    DateTimeOffset StartsAt,
    int Enrolled,
    IReadOnlyList<DashboardChallenge> Challenges);

public sealed record DashboardChallenge(Guid Id, string Prompt, double ExtraXp);

public sealed record DashboardThread(
    Guid Id,
    string Kind,
    string Title,
    string Status,
    int Posts,
    Guid CreatedByHeroId);

public sealed record DashboardCertificate(
    Guid Id,
    Guid HeroId,
    string HeroName,
    string Name,
    string Kind,
    string ReviewStatus);

public sealed record DashboardSocial(Guid Id, string From, string To, string Kind, string Message, DateTimeOffset CreatedAt);

public sealed record DashboardSnapshot(
    Guid ServerId,
    string ServerName,
    bool CanLead,
    bool CanModerate,
    IReadOnlyList<DashboardTodo> Todos,
    IReadOnlyList<DashboardQuest> OpenQuests,
    IReadOnlyList<DashboardHero> Roster,
    IReadOnlyList<DashboardGathering> Gatherings,
    IReadOnlyList<GatheringType> GatheringTypes,
    IReadOnlyList<DashboardThread> Threads,
    IReadOnlyList<DashboardCertificate> Certificates,
    IReadOnlyList<DashboardSocial> Social);

public sealed record GetDashboardQuery(Guid HeroId) : IRequest<DashboardSnapshot>;

public sealed class GetDashboardHandler : IRequestHandler<GetDashboardQuery, DashboardSnapshot>
{
    private readonly IHeroStore _heroes;
    private readonly IWorldStore _world;
    private readonly IQuestStore _quests;
    private readonly ICommunityStore _community;
    private readonly IInventoryStore _inventory;
    private readonly IProgressionCatalog _catalog;

    public GetDashboardHandler(
        IHeroStore heroes,
        IWorldStore world,
        IQuestStore quests,
        ICommunityStore community,
        IInventoryStore inventory,
        IProgressionCatalog catalog)
    {
        _heroes = heroes;
        _world = world;
        _quests = quests;
        _community = community;
        _inventory = inventory;
        _catalog = catalog;
    }

    public async Task<DashboardSnapshot> Handle(GetDashboardQuery request, CancellationToken cancellationToken)
    {
        var (server, membership) = await CommunityAccess.RequireMemberAsync(_world, request.HeroId, cancellationToken);
        var canLead = CommunityAccess.CanLead(server, membership, request.HeroId);
        var canModerate = CommunityAccess.CanModerate(server, membership, request.HeroId);

        var members = await _world.ListMembershipsByServerAsync(server.Id, cancellationToken);
        var heroes = (await _heroes.ListByIdsAsync(members.Select(x => x.HeroId).ToList(), cancellationToken))
            .ToDictionary(x => x.Id);
        var jobs = (await _catalog.ListJobsAsync(cancellationToken)).ToDictionary(x => x.Id);
        var types = (await _quests.ListTypesAsync(cancellationToken)).ToDictionary(x => x.Id);

        var roster = members
            .Select(m =>
            {
                heroes.TryGetValue(m.HeroId, out var hero);
                var jobName = hero is not null && jobs.TryGetValue(hero.JobClassId, out var job) ? job.Name : null;
                return new DashboardHero(m.HeroId, hero?.DisplayName ?? "Herói", jobName, m.IsModerator || server.OwnerHeroId == m.HeroId);
            })
            .OrderBy(x => x.DisplayName)
            .ToList();

        var openQuests = await _quests.ListOpenAsync(request.HeroId, membership.PartyId, cancellationToken);
        var questCards = openQuests.Select(q =>
        {
            var typeName = types.TryGetValue(q.QuestTypeId, out var t) ? t.Name : "Quest";
            return new DashboardQuest(
                q.Id,
                $"{typeName} · {q.Source}/{q.ExternalId}",
                q.Status.ToString(),
                q.Source,
                q.PartyId is not null && q.HeroId != request.HeroId);
        }).ToList();

        var gatherings = await _community.ListGatheringsAsync(server.Id, cancellationToken);
        var gatheringTypes = await _community.ListGatheringTypesAsync(server.Id, cancellationToken);
        var typeById = gatheringTypes.ToDictionary(x => x.Id);
        var gatheringCards = new List<DashboardGathering>();
        foreach (var gathering in gatherings.OrderBy(x => x.StartsAt))
        {
            var enrolled = await _community.ListEnrollmentsAsync(gathering.Id, cancellationToken);
            var challenges = await _community.ListChallengesAsync(gathering.Id, cancellationToken);
            var typeName = typeById.TryGetValue(gathering.TypeId, out var gt) ? gt.Name : "Evento";
            var kind = typeById.TryGetValue(gathering.TypeId, out var gk) ? gk.Kind.ToString() : GatheringKind.Optional.ToString();
            gatheringCards.Add(new DashboardGathering(
                gathering.Id,
                gathering.Title,
                typeName,
                kind,
                gathering.Status.ToString(),
                gathering.StartsAt,
                enrolled.Count,
                challenges.Select(c => new DashboardChallenge(c.Id, c.Prompt, c.ExtraXp)).ToList()));
        }

        var threads = await _community.ListThreadsAsync(server.Id, cancellationToken);
        var threadCards = new List<DashboardThread>();
        foreach (var thread in threads.OrderByDescending(x => x.CreatedAt).Take(20))
        {
            var posts = await _community.ListPostsAsync(thread.Id, cancellationToken);
            threadCards.Add(new DashboardThread(thread.Id, thread.Kind.ToString(), thread.Title, thread.Status.ToString(), posts.Count, thread.CreatedByHeroId));
        }

        var heroIds = members.Select(x => x.HeroId).ToList();
        var inventory = await _inventory.ListByHeroIdsAsync(heroIds, cancellationToken);
        var certs = inventory
            .Where(item => item.Kind is "certification" or "course" or "formation")
            .Where(item =>
                (canLead && item.ReviewStatus == CertificateReviewStatus.PendingLeader) ||
                (canModerate && item.ReviewStatus == CertificateReviewStatus.PendingHr))
            .Select(item => new DashboardCertificate(
                item.Id,
                item.HeroId,
                heroes.TryGetValue(item.HeroId, out var h) ? h.DisplayName : "Herói",
                item.Name,
                item.Kind,
                item.ReviewStatus.ToString()))
            .ToList();

        var social = (await _community.ListSocialAsync(server.Id, cancellationToken))
            .OrderByDescending(x => x.CreatedAt)
            .Take(12)
            .Select(n => new DashboardSocial(
                n.Id,
                heroes.TryGetValue(n.FromHeroId, out var from) ? from.DisplayName : "Herói",
                heroes.TryGetValue(n.ToHeroId, out var to) ? to.DisplayName : "Herói",
                n.Kind.ToString(),
                n.Message,
                n.CreatedAt))
            .ToList();

        var todos = new List<DashboardTodo>();
        foreach (var q in questCards.Take(8))
        {
            todos.Add(new DashboardTodo("quest", q.Label, "/dashboard#quests", q.Shared ? "Tarefa compartilhada da party" : "Sua quest aberta"));
        }

        foreach (var g in gatheringCards.Where(x => x.Status == nameof(GatheringStatus.Open)).Take(6))
        {
            var label = g.Kind == nameof(GatheringKind.Mandatory) ? "Obrigatório" : "Opcional";
            todos.Add(new DashboardTodo("event", g.Title, "/dashboard#eventos", $"{label} · {g.TypeName}"));
        }

        foreach (var t in threadCards.Where(x => x.Kind == nameof(ForumThreadKind.Challenge) && x.Status == nameof(ForumThreadStatus.Open)).Take(4))
        {
            todos.Add(new DashboardTodo("challenge", t.Title, "/dashboard#forum", "Desafio aberto no fórum"));
        }

        foreach (var c in certs.Take(6))
        {
            todos.Add(new DashboardTodo("certificate", c.Name, "/dashboard#rh", $"{c.HeroName} · {c.ReviewStatus}"));
        }

        if (todos.Count == 0)
        {
            todos.Add(new DashboardTodo("ok", "Nada pendente no momento", "/hero", "Continue a evolução na ficha"));
        }

        return new DashboardSnapshot(
            server.Id,
            server.Name,
            canLead,
            canModerate,
            todos,
            questCards,
            roster,
            gatheringCards,
            gatheringTypes,
            threadCards,
            certs,
            social);
    }
}

internal static class CommunityXp
{
    public static async Task AwardAsync(
        IXpLedger ledger,
        Guid heroId,
        XpSource source,
        double amount,
        string key,
        string note,
        CancellationToken cancellationToken)
    {
        if (amount <= 0 || await ledger.ExistsAsync(key, cancellationToken))
        {
            return;
        }

        await ledger.AppendAsync(new XpEntry
        {
            Id = Guid.CreateVersion7(),
            HeroId = heroId,
            Source = source,
            Amount = amount,
            IdempotencyKey = key,
            RecordedAt = DateTimeOffset.UtcNow,
            Note = note
        }, cancellationToken);
    }
}
