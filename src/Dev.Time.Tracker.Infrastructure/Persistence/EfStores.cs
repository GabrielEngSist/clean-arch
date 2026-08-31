using Dev.Time.Tracker.Application.Common.Interfaces;
using Dev.Time.Tracker.Domain.Experience;
using Dev.Time.Tracker.Domain.Heroes;
using Dev.Time.Tracker.Domain.Progression;
using Dev.Time.Tracker.Domain.Quests;
using Dev.Time.Tracker.Domain.World;
using Microsoft.EntityFrameworkCore;

namespace Dev.Time.Tracker.Infrastructure.Persistence;

public sealed class EfHeroStore : IHeroStore
{
    private readonly TrackerDbContext _db;

    public EfHeroStore(TrackerDbContext db) => _db = db;

    public Task<Hero?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        _db.Heroes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<Hero?> GetBySubjectAsync(string subject, CancellationToken cancellationToken) =>
        _db.Heroes.FirstOrDefaultAsync(x => x.Subject == subject, cancellationToken);

    public Task<Hero?> GetByExternalIdAsync(string heroExternalId, CancellationToken cancellationToken)
    {
        var key = heroExternalId.Trim();
        return _db.Heroes.FirstOrDefaultAsync(
            x => x.Email == key || x.Handle == key || x.Subject == key || x.Id.ToString() == key,
            cancellationToken);
    }

    public async Task SaveAsync(Hero hero, CancellationToken cancellationToken)
    {
        var tracked = await _db.Heroes.FindAsync([hero.Id], cancellationToken);
        if (tracked is null)
        {
            _db.Heroes.Add(hero);
        }
        else
        {
            _db.Entry(tracked).CurrentValues.SetValues(hero);
            tracked.Attributes = hero.Attributes;
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Hero>> ListByIdsAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken) =>
        await _db.Heroes.Where(x => ids.Contains(x.Id)).ToListAsync(cancellationToken);
}

public sealed class EfWorldStore : IWorldStore
{
    private readonly TrackerDbContext _db;

    public EfWorldStore(TrackerDbContext db) => _db = db;

    public Task<GameServer?> GetServerAsync(Guid id, CancellationToken cancellationToken) =>
        _db.Servers.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<GameServer?> GetServerByInviteAsync(string inviteCode, CancellationToken cancellationToken) =>
        _db.Servers.FirstOrDefaultAsync(x => x.InviteCode == inviteCode, cancellationToken);

    public async Task SaveServerAsync(GameServer server, CancellationToken cancellationToken)
    {
        await UpsertAsync(_db.Servers, server, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public Task<Guild?> GetGuildAsync(Guid id, CancellationToken cancellationToken) =>
        _db.Guilds.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Guild>> ListGuildsAsync(Guid serverId, CancellationToken cancellationToken) =>
        await _db.Guilds.Where(x => x.ServerId == serverId).ToListAsync(cancellationToken);

    public async Task SaveGuildAsync(Guild guild, CancellationToken cancellationToken)
    {
        await UpsertAsync(_db.Guilds, guild, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public Task<Party?> GetPartyAsync(Guid id, CancellationToken cancellationToken) =>
        _db.Parties.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Party>> ListPartiesAsync(Guid guildId, CancellationToken cancellationToken) =>
        await _db.Parties.Where(x => x.GuildId == guildId).ToListAsync(cancellationToken);

    public async Task SavePartyAsync(Party party, CancellationToken cancellationToken)
    {
        await UpsertAsync(_db.Parties, party, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public Task<Membership?> GetMembershipAsync(Guid heroId, Guid serverId, CancellationToken cancellationToken) =>
        _db.Memberships.FirstOrDefaultAsync(x => x.HeroId == heroId && x.ServerId == serverId, cancellationToken);

    public async Task<IReadOnlyList<Membership>> ListMembershipsByHeroAsync(Guid heroId, CancellationToken cancellationToken) =>
        await _db.Memberships.Where(x => x.HeroId == heroId).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Membership>> ListPartyMembersAsync(Guid partyId, CancellationToken cancellationToken) =>
        await _db.Memberships.Where(x => x.PartyId == partyId).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Membership>> ListMembershipsByServerAsync(Guid serverId, CancellationToken cancellationToken) =>
        await _db.Memberships.Where(x => x.ServerId == serverId).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Membership>> ListLeadersOfAsync(Guid heroId, Guid serverId, CancellationToken cancellationToken)
    {
        var member = await GetMembershipAsync(heroId, serverId, cancellationToken);
        if (member is null)
        {
            return [];
        }

        return await _db.Memberships
            .Where(x => x.ServerId == serverId && x.HeroId != heroId &&
                        ((member.PartyId != null && x.PartyId == member.PartyId && x.IsPartyLeader) ||
                         (member.GuildId != null && x.GuildId == member.GuildId && x.IsGuildLeader)))
            .ToListAsync(cancellationToken);
    }

    public async Task SaveMembershipAsync(Membership membership, CancellationToken cancellationToken)
    {
        await UpsertAsync(_db.Memberships, membership, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private static async Task UpsertAsync<T>(DbSet<T> set, T entity, CancellationToken cancellationToken) where T : class
    {
        var key = set.EntityType.FindPrimaryKey()?.Properties[0].PropertyInfo?.GetValue(entity);
        var tracked = key is null ? null : await set.FindAsync([key], cancellationToken);
        if (tracked is null)
        {
            set.Add(entity);
        }
        else
        {
            set.Entry(tracked).CurrentValues.SetValues(entity);
        }
    }
}

public sealed class EfQuestStore : IQuestStore
{
    private readonly TrackerDbContext _db;

    public EfQuestStore(TrackerDbContext db) => _db = db;

    public Task<QuestType?> GetTypeBySlugAsync(string slug, CancellationToken cancellationToken) =>
        _db.QuestTypes.FirstOrDefaultAsync(x => x.Slug == slug.Trim().ToLowerInvariant(), cancellationToken);

    public async Task<IReadOnlyList<QuestType>> ListTypesAsync(CancellationToken cancellationToken) =>
        await _db.QuestTypes.OrderBy(x => x.Name).ToListAsync(cancellationToken);

    public async Task SaveTypeAsync(QuestType questType, CancellationToken cancellationToken)
    {
        var tracked = await _db.QuestTypes.FindAsync([questType.Id], cancellationToken);
        if (tracked is null)
        {
            _db.QuestTypes.Add(questType);
        }
        else
        {
            _db.Entry(tracked).CurrentValues.SetValues(questType);
            tracked.AttributeHint = questType.AttributeHint;
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    public Task<Quest?> GetByExternalAsync(string source, string externalId, CancellationToken cancellationToken) =>
        _db.Quests.FirstOrDefaultAsync(
            x => x.Source == source.Trim().ToLowerInvariant() && x.ExternalId == externalId,
            cancellationToken);

    public async Task<IReadOnlyList<Quest>> ListChildrenAsync(Guid parentQuestId, CancellationToken cancellationToken) =>
        await _db.Quests.Where(x => x.ParentQuestId == parentQuestId).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Quest>> ListOpenAsync(Guid heroId, Guid? partyId, CancellationToken cancellationToken) =>
        await _db.Quests.Where(x =>
            x.Status == QuestStatus.Open &&
            (x.HeroId == heroId || (partyId != null && x.PartyId == partyId)))
            .ToListAsync(cancellationToken);

    public async Task SaveQuestAsync(Quest quest, CancellationToken cancellationToken)
    {
        var tracked = await _db.Quests.FindAsync([quest.Id], cancellationToken);
        if (tracked is null)
        {
            _db.Quests.Add(quest);
        }
        else
        {
            _db.Entry(tracked).CurrentValues.SetValues(quest);
        }

        await _db.SaveChangesAsync(cancellationToken);
    }
}

public sealed class EfXpLedger : IXpLedger
{
    private readonly TrackerDbContext _db;

    public EfXpLedger(TrackerDbContext db) => _db = db;

    public Task<bool> ExistsAsync(string idempotencyKey, CancellationToken cancellationToken) =>
        _db.XpEntries.AnyAsync(x => x.IdempotencyKey == idempotencyKey, cancellationToken);

    public async Task AppendAsync(XpEntry entry, CancellationToken cancellationToken)
    {
        _db.XpEntries.Add(entry);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<XpEntry>> ListByHeroAsync(Guid heroId, CancellationToken cancellationToken) =>
        await _db.XpEntries.Where(x => x.HeroId == heroId).OrderByDescending(x => x.RecordedAt).ToListAsync(cancellationToken);

    public async Task<double> SumByHeroAsync(Guid heroId, CancellationToken cancellationToken) =>
        await _db.XpEntries.Where(x => x.HeroId == heroId).SumAsync(x => x.Amount, cancellationToken);

    public async Task<double> MentorshipTodayAsync(Guid heroId, DateTimeOffset utcNow, CancellationToken cancellationToken)
    {
        var start = utcNow.UtcDateTime.Date;
        var end = start.AddDays(1);
        return await _db.XpEntries
            .Where(x => x.HeroId == heroId && x.Source == XpSource.Mentorship && x.RecordedAt >= start && x.RecordedAt < end)
            .SumAsync(x => x.Amount, cancellationToken);
    }
}

public sealed class EfInventoryStore : IInventoryStore
{
    private readonly TrackerDbContext _db;

    public EfInventoryStore(TrackerDbContext db) => _db = db;

    public async Task<IReadOnlyList<InventoryItem>> ListByHeroAsync(Guid heroId, CancellationToken cancellationToken) =>
        await _db.Inventory.Where(x => x.HeroId == heroId).OrderByDescending(x => x.EarnedOn).ToListAsync(cancellationToken);

    public Task<InventoryItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        _db.Inventory.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<InventoryItem>> ListByHeroIdsAsync(IReadOnlyList<Guid> heroIds, CancellationToken cancellationToken) =>
        await _db.Inventory.Where(x => heroIds.Contains(x.HeroId)).ToListAsync(cancellationToken);

    public async Task SaveAsync(InventoryItem item, CancellationToken cancellationToken)
    {
        var tracked = await _db.Inventory.FindAsync([item.Id], cancellationToken);
        if (tracked is null)
        {
            _db.Inventory.Add(item);
        }
        else
        {
            _db.Entry(tracked).CurrentValues.SetValues(item);
        }

        await _db.SaveChangesAsync(cancellationToken);
    }
}

public sealed class EfProgressionCatalog : IProgressionCatalog
{
    private readonly TrackerDbContext _db;

    public EfProgressionCatalog(TrackerDbContext db) => _db = db;

    public Task<JobClass?> GetJobAsync(Guid id, CancellationToken cancellationToken) =>
        _db.JobClasses.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<JobClass?> GetJobBySlugAsync(string slug, CancellationToken cancellationToken) =>
        _db.JobClasses.FirstOrDefaultAsync(x => x.Slug == slug.Trim().ToLowerInvariant(), cancellationToken);

    public async Task<IReadOnlyList<JobClass>> ListJobsAsync(CancellationToken cancellationToken) =>
        await _db.JobClasses.OrderBy(x => x.LadderOrder).ToListAsync(cancellationToken);

    public Task<Archetype?> GetArchetypeAsync(Guid id, CancellationToken cancellationToken) =>
        _db.Archetypes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<Archetype?> GetArchetypeBySlugAsync(string slug, CancellationToken cancellationToken) =>
        _db.Archetypes.FirstOrDefaultAsync(x => x.Slug == slug.Trim().ToLowerInvariant(), cancellationToken);

    public async Task<IReadOnlyList<Archetype>> ListArchetypesAsync(CancellationToken cancellationToken) =>
        await _db.Archetypes.OrderBy(x => x.Name).ToListAsync(cancellationToken);
}

public sealed class EfWebhookCredentialStore : IWebhookCredentialStore
{
    private readonly TrackerDbContext _db;

    public EfWebhookCredentialStore(TrackerDbContext db) => _db = db;

    public async Task<WebhookCredential?> GetBySourceAsync(string source, CancellationToken cancellationToken)
    {
        var row = await _db.WebhookCredentials.FirstOrDefaultAsync(
            x => x.Source == source.Trim().ToLowerInvariant(),
            cancellationToken);
        return row is null
            ? null
            : new WebhookCredential
            {
                Id = row.Id,
                Source = row.Source,
                Secret = row.Secret,
                ServerId = row.ServerId
            };
    }

    public async Task SaveAsync(WebhookCredential credential, CancellationToken cancellationToken)
    {
        var row = await _db.WebhookCredentials.FirstOrDefaultAsync(x => x.Source == credential.Source, cancellationToken);
        if (row is null)
        {
            _db.WebhookCredentials.Add(new WebhookCredentialRow
            {
                Id = credential.Id == Guid.Empty ? Guid.CreateVersion7() : credential.Id,
                Source = credential.Source.Trim().ToLowerInvariant(),
                Secret = credential.Secret,
                ServerId = credential.ServerId
            });
        }
        else
        {
            row.Secret = credential.Secret;
        }

        await _db.SaveChangesAsync(cancellationToken);
    }
}

public sealed class EfIntegrationStore : IIntegrationStore
{
    private readonly TrackerDbContext _db;

    public EfIntegrationStore(TrackerDbContext db) => _db = db;

    public Task<Integration?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        _db.Integrations.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Integration>> ListByServerAsync(Guid serverId, CancellationToken cancellationToken) =>
        await _db.Integrations.Where(x => x.ServerId == serverId).OrderBy(x => x.CreatedAt).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Integration>> ListByPrefixAsync(string keyPrefix, CancellationToken cancellationToken) =>
        await _db.Integrations.Where(x => x.KeyPrefix == keyPrefix).ToListAsync(cancellationToken);

    public Task<Integration?> GetByServerAndSlugAsync(Guid serverId, string sourceSlug, CancellationToken cancellationToken) =>
        _db.Integrations.FirstOrDefaultAsync(
            x => x.ServerId == serverId && x.SourceSlug == sourceSlug.Trim().ToLowerInvariant(),
            cancellationToken);

    public async Task SaveAsync(Integration integration, CancellationToken cancellationToken)
    {
        var row = await _db.Integrations.FirstOrDefaultAsync(x => x.Id == integration.Id, cancellationToken);
        if (row is null)
        {
            _db.Integrations.Add(integration);
        }
        else
        {
            row.Name = integration.Name;
            row.GuildId = integration.GuildId;
            row.PartyId = integration.PartyId;
            row.KeyPrefix = integration.KeyPrefix;
            row.KeyHash = integration.KeyHash;
            row.Secret = integration.Secret;
            row.RevokedAt = integration.RevokedAt;
        }

        await _db.SaveChangesAsync(cancellationToken);
    }
}
