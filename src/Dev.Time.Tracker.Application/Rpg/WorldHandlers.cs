using Dev.Time.Tracker.Application.Common.Interfaces;
using Dev.Time.Tracker.Domain.World;

using MediatR;

namespace Dev.Time.Tracker.Application.Rpg;

public sealed record CreateServerCommand(Guid OwnerHeroId, string Name) : IRequest<GameServer>;

public sealed class CreateServerHandler : IRequestHandler<CreateServerCommand, GameServer>
{
    private readonly IHeroStore _heroes;
    private readonly IWorldStore _world;

    public CreateServerHandler(IHeroStore heroes, IWorldStore world)
    {
        _heroes = heroes;
        _world = world;
    }

    public async Task<GameServer> Handle(CreateServerCommand request, CancellationToken cancellationToken)
    {
        var hero = await _heroes.GetByIdAsync(request.OwnerHeroId, cancellationToken)
                   ?? throw new ArgumentException("Herói não encontrado.");
        if (hero.ActiveServerId is not null)
        {
            throw new ArgumentException("Este herói já pertence a um servidor. O MVP permite um servidor ativo.");
        }

        var server = new GameServer
        {
            Id = Guid.CreateVersion7(),
            Name = request.Name.Trim(),
            InviteCode = Guid.CreateVersion7().ToString("N")[..8],
            IndividualLeaderboardEnabled = false,
            OwnerHeroId = hero.Id,
            CreatedAt = DateTimeOffset.UtcNow
        };
        await _world.SaveServerAsync(server, cancellationToken);

        var membership = new Membership
        {
            Id = Guid.CreateVersion7(),
            HeroId = hero.Id,
            ServerId = server.Id,
            IsGuildLeader = true,
            IsPartyLeader = true
        };
        await _world.SaveMembershipAsync(membership, cancellationToken);

        hero.ActiveServerId = server.Id;
        await _heroes.SaveAsync(hero, cancellationToken);
        return server;
    }
}

public sealed record JoinServerCommand(Guid HeroId, string InviteCode, Guid? GuildId, Guid? PartyId) : IRequest<Membership>;

public sealed class JoinServerHandler : IRequestHandler<JoinServerCommand, Membership>
{
    private readonly IHeroStore _heroes;
    private readonly IWorldStore _world;

    public JoinServerHandler(IHeroStore heroes, IWorldStore world)
    {
        _heroes = heroes;
        _world = world;
    }

    public async Task<Membership> Handle(JoinServerCommand request, CancellationToken cancellationToken)
    {
        var hero = await _heroes.GetByIdAsync(request.HeroId, cancellationToken)
                   ?? throw new ArgumentException("Herói não encontrado.");
        if (hero.ActiveServerId is not null)
        {
            throw new ArgumentException("Este herói já pertence a um servidor.");
        }

        var server = await _world.GetServerByInviteAsync(request.InviteCode.Trim(), cancellationToken)
                     ?? throw new ArgumentException("Convite inválido.");

        var membership = new Membership
        {
            Id = Guid.CreateVersion7(),
            HeroId = hero.Id,
            ServerId = server.Id,
            GuildId = request.GuildId,
            PartyId = request.PartyId
        };
        await _world.SaveMembershipAsync(membership, cancellationToken);
        hero.ActiveServerId = server.Id;
        await _heroes.SaveAsync(hero, cancellationToken);
        return membership;
    }
}

public sealed record CreateGuildCommand(Guid HeroId, Guid ServerId, string Name, Guid? ParentGuildId) : IRequest<Guild>;

public sealed class CreateGuildHandler : IRequestHandler<CreateGuildCommand, Guild>
{
    private readonly IWorldStore _world;

    public CreateGuildHandler(IWorldStore world) => _world = world;

    public async Task<Guild> Handle(CreateGuildCommand request, CancellationToken cancellationToken)
    {
        var membership = await _world.GetMembershipAsync(request.HeroId, request.ServerId, cancellationToken)
                         ?? throw new ArgumentException("Herói não pertence a este servidor.");
        var server = await _world.GetServerAsync(request.ServerId, cancellationToken)
                     ?? throw new ArgumentException("Servidor não encontrado.");
        if (server.OwnerHeroId != request.HeroId && !membership.IsGuildLeader)
        {
            throw new ArgumentException("Apenas donos ou líderes de guild podem criar guilds.");
        }

        var guild = new Guild
        {
            Id = Guid.CreateVersion7(),
            ServerId = request.ServerId,
            Name = request.Name.Trim(),
            ParentGuildId = request.ParentGuildId
        };
        await _world.SaveGuildAsync(guild, cancellationToken);
        return guild;
    }
}

public sealed record CreatePartyCommand(Guid HeroId, Guid GuildId, string Name) : IRequest<Party>;

public sealed class CreatePartyHandler : IRequestHandler<CreatePartyCommand, Party>
{
    private readonly IWorldStore _world;

    public CreatePartyHandler(IWorldStore world) => _world = world;

    public async Task<Party> Handle(CreatePartyCommand request, CancellationToken cancellationToken)
    {
        var guild = await _world.GetGuildAsync(request.GuildId, cancellationToken)
                    ?? throw new ArgumentException("Guild não encontrada.");
        var membership = await _world.GetMembershipAsync(request.HeroId, guild.ServerId, cancellationToken)
                         ?? throw new ArgumentException("Herói não pertence a este servidor.");
        if (!membership.IsGuildLeader && !membership.IsPartyLeader)
        {
            var server = await _world.GetServerAsync(guild.ServerId, cancellationToken);
            if (server?.OwnerHeroId != request.HeroId)
            {
                throw new ArgumentException("Apenas líderes podem criar parties.");
            }
        }

        var party = new Party
        {
            Id = Guid.CreateVersion7(),
            GuildId = guild.Id,
            Name = request.Name.Trim()
        };
        await _world.SavePartyAsync(party, cancellationToken);
        return party;
    }
}

public sealed record AssignMembershipCommand(
    Guid ActorHeroId,
    Guid TargetHeroId,
    Guid ServerId,
    Guid? GuildId,
    Guid? PartyId,
    bool IsPartyLeader,
    bool IsGuildLeader,
    bool IsModerator = false) : IRequest<Membership>;

public sealed class AssignMembershipHandler : IRequestHandler<AssignMembershipCommand, Membership>
{
    private readonly IWorldStore _world;

    public AssignMembershipHandler(IWorldStore world) => _world = world;

    public async Task<Membership> Handle(AssignMembershipCommand request, CancellationToken cancellationToken)
    {
        var actor = await _world.GetMembershipAsync(request.ActorHeroId, request.ServerId, cancellationToken)
                    ?? throw new ArgumentException("Você não pertence a este servidor.");
        var server = await _world.GetServerAsync(request.ServerId, cancellationToken)
                     ?? throw new ArgumentException("Servidor não encontrado.");
        if (server.OwnerHeroId != request.ActorHeroId && !actor.IsGuildLeader)
        {
            throw new ArgumentException("Apenas donos ou líderes de guild podem posicionar heróis.");
        }

        var target = await _world.GetMembershipAsync(request.TargetHeroId, request.ServerId, cancellationToken)
                     ?? throw new ArgumentException("Herói alvo não está neste servidor.");
        target.GuildId = request.GuildId;
        target.PartyId = request.PartyId;
        target.IsPartyLeader = request.IsPartyLeader;
        target.IsGuildLeader = request.IsGuildLeader;
        if (server.OwnerHeroId == request.ActorHeroId)
        {
            target.IsModerator = request.IsModerator;
        }
        await _world.SaveMembershipAsync(target, cancellationToken);
        return target;
    }
}

public sealed record GetPartySheetQuery(Guid HeroId, Guid PartyId) : IRequest<PartySheet?>;

public sealed record PartyMemberView(Guid HeroId, string DisplayName, string JobName, bool IsLeader, double TotalXp);

public sealed record PartySheet(
    Party Party,
    Guild Guild,
    GameServer Server,
    double SharedXp,
    IReadOnlyList<PartyMemberView> Members,
    bool IndividualLeaderboardEnabled);

public sealed class GetPartySheetHandler : IRequestHandler<GetPartySheetQuery, PartySheet?>
{
    private readonly IWorldStore _world;
    private readonly IHeroStore _heroes;
    private readonly IProgressionCatalog _catalog;
    private readonly IXpLedger _ledger;

    public GetPartySheetHandler(IWorldStore world, IHeroStore heroes, IProgressionCatalog catalog, IXpLedger ledger)
    {
        _world = world;
        _heroes = heroes;
        _catalog = catalog;
        _ledger = ledger;
    }

    public async Task<PartySheet?> Handle(GetPartySheetQuery request, CancellationToken cancellationToken)
    {
        var party = await _world.GetPartyAsync(request.PartyId, cancellationToken);
        if (party is null)
        {
            return null;
        }

        var guild = await _world.GetGuildAsync(party.GuildId, cancellationToken)
                    ?? throw new InvalidOperationException("Guild da party não encontrada.");
        var viewer = await _world.GetMembershipAsync(request.HeroId, guild.ServerId, cancellationToken);
        if (viewer is null || viewer.PartyId != party.Id)
        {
            throw new ArgumentException("Só membros da party podem ver esta ficha.");
        }

        var server = await _world.GetServerAsync(guild.ServerId, cancellationToken)
                     ?? throw new InvalidOperationException("Servidor não encontrado.");
        var members = await _world.ListPartyMembersAsync(party.Id, cancellationToken);
        var views = new List<PartyMemberView>();
        foreach (var member in members)
        {
            var hero = await _heroes.GetByIdAsync(member.HeroId, cancellationToken);
            if (hero is null)
            {
                continue;
            }

            var job = await _catalog.GetJobAsync(hero.JobClassId, cancellationToken);
            var xp = server.IndividualLeaderboardEnabled
                ? await _ledger.SumByHeroAsync(hero.Id, cancellationToken)
                : 0;
            views.Add(new PartyMemberView(hero.Id, hero.DisplayName, job?.Name ?? "—", member.IsPartyLeader, xp));
        }

        return new PartySheet(party, guild, server, party.SharedXp, views, server.IndividualLeaderboardEnabled);
    }
}

public sealed record ListWorldQuery(Guid HeroId) : IRequest<WorldOverview?>;

public sealed record WorldOverview(GameServer Server, IReadOnlyList<Guild> Guilds, IReadOnlyList<Party> Parties, Membership Membership);

public sealed class ListWorldHandler : IRequestHandler<ListWorldQuery, WorldOverview?>
{
    private readonly IHeroStore _heroes;
    private readonly IWorldStore _world;

    public ListWorldHandler(IHeroStore heroes, IWorldStore world)
    {
        _heroes = heroes;
        _world = world;
    }

    public async Task<WorldOverview?> Handle(ListWorldQuery request, CancellationToken cancellationToken)
    {
        var hero = await _heroes.GetByIdAsync(request.HeroId, cancellationToken);
        if (hero?.ActiveServerId is null)
        {
            return null;
        }

        var server = await _world.GetServerAsync(hero.ActiveServerId.Value, cancellationToken);
        if (server is null)
        {
            return null;
        }

        var membership = await _world.GetMembershipAsync(hero.Id, server.Id, cancellationToken)
                         ?? throw new InvalidOperationException("Membership ausente.");
        var guilds = await _world.ListGuildsAsync(server.Id, cancellationToken);
        var parties = new List<Party>();
        foreach (var guild in guilds)
        {
            parties.AddRange(await _world.ListPartiesAsync(guild.Id, cancellationToken));
        }

        return new WorldOverview(server, guilds, parties, membership);
    }
}