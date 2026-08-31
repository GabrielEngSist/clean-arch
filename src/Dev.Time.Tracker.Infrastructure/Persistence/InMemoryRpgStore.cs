using Dev.Time.Tracker.Application.Common.Interfaces;
using Dev.Time.Tracker.Domain.Catalog;
using Dev.Time.Tracker.Domain.Community;
using Dev.Time.Tracker.Domain.Experience;
using Dev.Time.Tracker.Domain.Heroes;
using Dev.Time.Tracker.Domain.Progression;
using Dev.Time.Tracker.Domain.Quests;
using Dev.Time.Tracker.Domain.World;

namespace Dev.Time.Tracker.Infrastructure.Persistence;

public sealed class InMemoryRpgStore :
    IHeroStore,
    IWorldStore,
    IQuestStore,
    IXpLedger,
    IInventoryStore,
    IProgressionCatalog,
    IWebhookCredentialStore,
    IIntegrationStore,
    ICommunityStore
{
    private readonly Lock _lock = new();
    private readonly Dictionary<Guid, Hero> _heroes = [];
    private readonly Dictionary<Guid, JobClass> _jobs = CatalogSeed.JobClasses.ToDictionary(x => x.Id);
    private readonly Dictionary<Guid, Archetype> _archetypes = CatalogSeed.Archetypes.ToDictionary(x => x.Id);
    private readonly Dictionary<Guid, InventoryItem> _inventory = [];
    private readonly Dictionary<Guid, GameServer> _servers = [];
    private readonly Dictionary<Guid, Guild> _guilds = [];
    private readonly Dictionary<Guid, Party> _parties = [];
    private readonly Dictionary<Guid, Membership> _memberships = [];
    private readonly Dictionary<Guid, QuestType> _questTypes = CatalogSeed.QuestTypes.ToDictionary(x => x.Id);
    private readonly Dictionary<Guid, Quest> _quests = [];
    private readonly Dictionary<Guid, XpEntry> _xp = [];
    private readonly Dictionary<string, WebhookCredential> _webhooks = [];
    private readonly Dictionary<Guid, Integration> _integrations = [];
    private readonly Dictionary<Guid, GatheringType> _gatheringTypes = CatalogSeed.GatheringTypes.ToDictionary(x => x.Id);
    private readonly Dictionary<Guid, Gathering> _gatherings = [];
    private readonly Dictionary<Guid, GatheringEnrollment> _enrollments = [];
    private readonly Dictionary<Guid, GatheringChallenge> _challenges = [];
    private readonly Dictionary<Guid, GatheringChallengeAnswer> _answers = [];
    private readonly Dictionary<Guid, ForumThread> _threads = [];
    private readonly Dictionary<Guid, ForumPost> _posts = [];
    private readonly Dictionary<Guid, SocialNote> _social = [];

    public void SeedWebhook(string source, string secret)
    {
        lock (_lock)
        {
            _webhooks[source.Trim().ToLowerInvariant()] = new WebhookCredential
            {
                Id = Guid.CreateVersion7(),
                Source = source.Trim().ToLowerInvariant(),
                Secret = secret
            };
        }
    }

    public Task<Hero?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult(_heroes.TryGetValue(id, out var hero) ? Clone(hero) : null);
        }
    }

    public Task<Hero?> GetBySubjectAsync(string subject, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult(_heroes.Values.FirstOrDefault(x => x.Subject == subject) is { } hero ? Clone(hero) : null);
        }
    }

    public Task<Hero?> GetByExternalIdAsync(string heroExternalId, CancellationToken cancellationToken)
    {
        var key = heroExternalId.Trim();
        lock (_lock)
        {
            var hero = _heroes.Values.FirstOrDefault(x =>
                x.Email == key || x.Handle == key || x.Subject == key || x.Id.ToString() == key);
            return Task.FromResult(hero is null ? null : Clone(hero));
        }
    }

    public Task SaveAsync(Hero hero, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            _heroes[hero.Id] = Clone(hero);
        }
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Hero>> ListByIdsAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyList<Hero>>(
                ids.Distinct().Select(id => _heroes.TryGetValue(id, out var hero) ? Clone(hero) : null)
                    .Where(x => x is not null)
                    .Cast<Hero>()
                    .ToList());
        }
    }

    public Task<GameServer?> GetServerAsync(Guid id, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult(_servers.TryGetValue(id, out var item) ? item : null);
        }
    }

    public Task<GameServer?> GetServerByInviteAsync(string inviteCode, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult(_servers.Values.FirstOrDefault(x => x.InviteCode == inviteCode));
        }
    }

    public Task SaveServerAsync(GameServer server, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            _servers[server.Id] = server;
        }
        return Task.CompletedTask;
    }

    public Task<Guild?> GetGuildAsync(Guid id, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult(_guilds.TryGetValue(id, out var item) ? item : null);
        }
    }

    public Task<IReadOnlyList<Guild>> ListGuildsAsync(Guid serverId, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyList<Guild>>(_guilds.Values.Where(x => x.ServerId == serverId).ToList());
        }
    }

    public Task SaveGuildAsync(Guild guild, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            _guilds[guild.Id] = guild;
        }
        return Task.CompletedTask;
    }

    public Task<Party?> GetPartyAsync(Guid id, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult(_parties.TryGetValue(id, out var item) ? item : null);
        }
    }

    public Task<IReadOnlyList<Party>> ListPartiesAsync(Guid guildId, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyList<Party>>(_parties.Values.Where(x => x.GuildId == guildId).ToList());
        }
    }

    public Task SavePartyAsync(Party party, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            _parties[party.Id] = party;
        }
        return Task.CompletedTask;
    }

    public Task<Membership?> GetMembershipAsync(Guid heroId, Guid serverId, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult(_memberships.Values.FirstOrDefault(x => x.HeroId == heroId && x.ServerId == serverId));
        }
    }

    public Task<IReadOnlyList<Membership>> ListMembershipsByHeroAsync(Guid heroId, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyList<Membership>>(_memberships.Values.Where(x => x.HeroId == heroId).ToList());
        }
    }

    public Task<IReadOnlyList<Membership>> ListPartyMembersAsync(Guid partyId, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyList<Membership>>(_memberships.Values.Where(x => x.PartyId == partyId).ToList());
        }
    }

    public Task<IReadOnlyList<Membership>> ListMembershipsByServerAsync(Guid serverId, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyList<Membership>>(_memberships.Values.Where(x => x.ServerId == serverId).ToList());
        }
    }

    public Task<IReadOnlyList<Membership>> ListLeadersOfAsync(Guid heroId, Guid serverId, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            var member = _memberships.Values.FirstOrDefault(x => x.HeroId == heroId && x.ServerId == serverId);
            if (member is null)
            {
                return Task.FromResult<IReadOnlyList<Membership>>([]);
            }

            var leaders = _memberships.Values.Where(x =>
                x.ServerId == serverId &&
                x.HeroId != heroId &&
                ((member.PartyId is not null && x.PartyId == member.PartyId && x.IsPartyLeader) ||
                 (member.GuildId is not null && x.GuildId == member.GuildId && x.IsGuildLeader))).ToList();
            return Task.FromResult<IReadOnlyList<Membership>>(leaders);
        }
    }

    public Task SaveMembershipAsync(Membership membership, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            _memberships[membership.Id] = membership;
        }
        return Task.CompletedTask;
    }

    public Task<QuestType?> GetTypeBySlugAsync(string slug, CancellationToken cancellationToken)
    {
        var key = slug.Trim().ToLowerInvariant();
        lock (_lock)
        {
            return Task.FromResult(_questTypes.Values.FirstOrDefault(x => x.Slug == key));
        }
    }

    public Task<IReadOnlyList<QuestType>> ListTypesAsync(CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyList<QuestType>>(_questTypes.Values.OrderBy(x => x.Name).ToList());
        }
    }

    public Task SaveTypeAsync(QuestType questType, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            _questTypes[questType.Id] = questType;
        }
        return Task.CompletedTask;
    }

    public Task<Quest?> GetByExternalAsync(string source, string externalId, CancellationToken cancellationToken)
    {
        var src = source.Trim().ToLowerInvariant();
        lock (_lock)
        {
            return Task.FromResult(_quests.Values.FirstOrDefault(x => x.Source == src && x.ExternalId == externalId));
        }
    }

    public Task<IReadOnlyList<Quest>> ListChildrenAsync(Guid parentQuestId, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyList<Quest>>(_quests.Values.Where(x => x.ParentQuestId == parentQuestId).ToList());
        }
    }

    public Task<IReadOnlyList<Quest>> ListOpenAsync(Guid heroId, Guid? partyId, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyList<Quest>>(_quests.Values
                .Where(x => x.Status == QuestStatus.Open &&
                            (x.HeroId == heroId || (partyId is not null && x.PartyId == partyId)))
                .ToList());
        }
    }

    public Task SaveQuestAsync(Quest quest, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            _quests[quest.Id] = quest;
        }
        return Task.CompletedTask;
    }

    public Task<bool> ExistsAsync(string idempotencyKey, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult(_xp.Values.Any(x => x.IdempotencyKey == idempotencyKey));
        }
    }

    public Task AppendAsync(XpEntry entry, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            if (_xp.Values.Any(x => x.IdempotencyKey == entry.IdempotencyKey))
            {
                return Task.CompletedTask;
            }

            _xp[entry.Id] = entry;
        }
        return Task.CompletedTask;
    }

    Task<IReadOnlyList<XpEntry>> IXpLedger.ListByHeroAsync(Guid heroId, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyList<XpEntry>>(
                _xp.Values.Where(x => x.HeroId == heroId).OrderByDescending(x => x.RecordedAt).ToList());
        }
    }

    public Task<double> SumByHeroAsync(Guid heroId, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult(_xp.Values.Where(x => x.HeroId == heroId).Sum(x => x.Amount));
        }
    }

    public Task<double> MentorshipTodayAsync(Guid heroId, DateTimeOffset utcNow, CancellationToken cancellationToken)
    {
        var start = utcNow.UtcDateTime.Date;
        var end = start.AddDays(1);
        lock (_lock)
        {
            return Task.FromResult(_xp.Values
                .Where(x => x.HeroId == heroId && x.Source == XpSource.Mentorship && x.RecordedAt >= start && x.RecordedAt < end)
                .Sum(x => x.Amount));
        }
    }

    Task<IReadOnlyList<InventoryItem>> IInventoryStore.ListByHeroAsync(Guid heroId, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyList<InventoryItem>>(
                _inventory.Values.Where(x => x.HeroId == heroId).ToList());
        }
    }

    Task<InventoryItem?> IInventoryStore.GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult(_inventory.TryGetValue(id, out var item) ? item : null);
        }
    }

    public Task<IReadOnlyList<InventoryItem>> ListByHeroIdsAsync(IReadOnlyList<Guid> heroIds, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            var set = heroIds.ToHashSet();
            return Task.FromResult<IReadOnlyList<InventoryItem>>(
                _inventory.Values.Where(x => set.Contains(x.HeroId)).ToList());
        }
    }

    public Task SaveAsync(InventoryItem item, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            _inventory[item.Id] = item;
        }
        return Task.CompletedTask;
    }

    public Task<JobClass?> GetJobAsync(Guid id, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult(_jobs.TryGetValue(id, out var job) ? job : null);
        }
    }

    public Task<JobClass?> GetJobBySlugAsync(string slug, CancellationToken cancellationToken)
    {
        var key = slug.Trim().ToLowerInvariant();
        lock (_lock)
        {
            return Task.FromResult(_jobs.Values.FirstOrDefault(x => x.Slug == key));
        }
    }

    public Task<IReadOnlyList<JobClass>> ListJobsAsync(CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyList<JobClass>>(_jobs.Values.OrderBy(x => x.LadderOrder).ToList());
        }
    }

    public Task<Archetype?> GetArchetypeAsync(Guid id, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult(_archetypes.TryGetValue(id, out var item) ? item : null);
        }
    }

    public Task<Archetype?> GetArchetypeBySlugAsync(string slug, CancellationToken cancellationToken)
    {
        var key = slug.Trim().ToLowerInvariant();
        lock (_lock)
        {
            return Task.FromResult(_archetypes.Values.FirstOrDefault(x => x.Slug == key));
        }
    }

    public Task<IReadOnlyList<Archetype>> ListArchetypesAsync(CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyList<Archetype>>(_archetypes.Values.OrderBy(x => x.Name).ToList());
        }
    }

    public Task<WebhookCredential?> GetBySourceAsync(string source, CancellationToken cancellationToken)
    {
        var key = source.Trim().ToLowerInvariant();
        lock (_lock)
        {
            return Task.FromResult(_webhooks.TryGetValue(key, out var item) ? item : null);
        }
    }

    public Task SaveAsync(WebhookCredential credential, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            _webhooks[credential.Source.Trim().ToLowerInvariant()] = credential;
        }
        return Task.CompletedTask;
    }

    Task<Integration?> IIntegrationStore.GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult(_integrations.TryGetValue(id, out var item) ? item : null);
        }
    }

    public Task<IReadOnlyList<Integration>> ListByServerAsync(Guid serverId, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyList<Integration>>(
                _integrations.Values.Where(x => x.ServerId == serverId).OrderBy(x => x.CreatedAt).ToList());
        }
    }

    public Task<IReadOnlyList<Integration>> ListByPrefixAsync(string keyPrefix, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyList<Integration>>(
                _integrations.Values.Where(x => x.KeyPrefix == keyPrefix).ToList());
        }
    }

    public Task<Integration?> GetByServerAndSlugAsync(Guid serverId, string sourceSlug, CancellationToken cancellationToken)
    {
        var slug = sourceSlug.Trim().ToLowerInvariant();
        lock (_lock)
        {
            return Task.FromResult(_integrations.Values.FirstOrDefault(x => x.ServerId == serverId && x.SourceSlug == slug));
        }
    }

    public Task SaveAsync(Integration integration, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            _integrations[integration.Id] = integration;
        }
        return Task.CompletedTask;
    }

    public Task<GatheringType?> GetGatheringTypeAsync(Guid id, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult(_gatheringTypes.TryGetValue(id, out var item) ? item : null);
        }
    }

    public Task<IReadOnlyList<GatheringType>> ListGatheringTypesAsync(Guid? serverId, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyList<GatheringType>>(
                _gatheringTypes.Values.Where(x => x.ServerId is null || x.ServerId == serverId).ToList());
        }
    }

    public Task SaveGatheringTypeAsync(GatheringType type, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            _gatheringTypes[type.Id] = type;
        }
        return Task.CompletedTask;
    }

    public Task<Gathering?> GetGatheringAsync(Guid id, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult(_gatherings.TryGetValue(id, out var item) ? item : null);
        }
    }

    public Task<IReadOnlyList<Gathering>> ListGatheringsAsync(Guid serverId, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyList<Gathering>>(_gatherings.Values.Where(x => x.ServerId == serverId).ToList());
        }
    }

    public Task SaveGatheringAsync(Gathering gathering, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            _gatherings[gathering.Id] = gathering;
        }
        return Task.CompletedTask;
    }

    public Task<GatheringEnrollment?> GetEnrollmentAsync(Guid gatheringId, Guid heroId, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult(_enrollments.Values.FirstOrDefault(x => x.GatheringId == gatheringId && x.HeroId == heroId));
        }
    }

    public Task<IReadOnlyList<GatheringEnrollment>> ListEnrollmentsAsync(Guid gatheringId, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyList<GatheringEnrollment>>(_enrollments.Values.Where(x => x.GatheringId == gatheringId).ToList());
        }
    }

    public Task SaveEnrollmentAsync(GatheringEnrollment enrollment, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            _enrollments[enrollment.Id] = enrollment;
        }
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<GatheringChallenge>> ListChallengesAsync(Guid gatheringId, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyList<GatheringChallenge>>(_challenges.Values.Where(x => x.GatheringId == gatheringId).ToList());
        }
    }

    public Task SaveChallengeAsync(GatheringChallenge challenge, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            _challenges[challenge.Id] = challenge;
        }
        return Task.CompletedTask;
    }

    public Task<GatheringChallenge?> GetChallengeAsync(Guid id, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult(_challenges.TryGetValue(id, out var item) ? item : null);
        }
    }

    public Task<GatheringChallengeAnswer?> GetAnswerAsync(Guid challengeId, Guid heroId, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult(_answers.Values.FirstOrDefault(x => x.ChallengeId == challengeId && x.HeroId == heroId));
        }
    }

    public Task SaveAnswerAsync(GatheringChallengeAnswer answer, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            _answers[answer.Id] = answer;
        }
        return Task.CompletedTask;
    }

    public Task<ForumThread?> GetThreadAsync(Guid id, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult(_threads.TryGetValue(id, out var item) ? item : null);
        }
    }

    public Task<IReadOnlyList<ForumThread>> ListThreadsAsync(Guid serverId, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyList<ForumThread>>(_threads.Values.Where(x => x.ServerId == serverId).ToList());
        }
    }

    public Task SaveThreadAsync(ForumThread thread, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            _threads[thread.Id] = thread;
        }
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<ForumPost>> ListPostsAsync(Guid threadId, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyList<ForumPost>>(_posts.Values.Where(x => x.ThreadId == threadId).OrderBy(x => x.CreatedAt).ToList());
        }
    }

    public Task SavePostAsync(ForumPost post, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            _posts[post.Id] = post;
        }
        return Task.CompletedTask;
    }

    public Task SaveSocialAsync(SocialNote note, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            _social[note.Id] = note;
        }
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<SocialNote>> ListSocialAsync(Guid serverId, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyList<SocialNote>>(_social.Values.Where(x => x.ServerId == serverId).ToList());
        }
    }

    private static Hero Clone(Hero hero) => new()
    {
        Id = hero.Id,
        DisplayName = hero.DisplayName,
        Subject = hero.Subject,
        Email = hero.Email,
        Handle = hero.Handle,
        JobClassId = hero.JobClassId,
        ArchetypeId = hero.ArchetypeId,
        ActiveServerId = hero.ActiveServerId,
        Attributes = hero.Attributes,
        CreatedAt = hero.CreatedAt
    };
}
