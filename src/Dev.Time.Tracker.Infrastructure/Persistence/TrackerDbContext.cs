using Dev.Time.Tracker.Domain.Community;
using Dev.Time.Tracker.Domain.Experience;
using Dev.Time.Tracker.Domain.Heroes;
using Dev.Time.Tracker.Domain.Progression;
using Dev.Time.Tracker.Domain.Quests;
using Dev.Time.Tracker.Domain.World;
using Microsoft.EntityFrameworkCore;

namespace Dev.Time.Tracker.Infrastructure.Persistence;

public sealed class TrackerDbContext : DbContext
{
    public TrackerDbContext(DbContextOptions<TrackerDbContext> options)
        : base(options)
    {
    }

    public DbSet<Hero> Heroes => Set<Hero>();
    public DbSet<JobClass> JobClasses => Set<JobClass>();
    public DbSet<Archetype> Archetypes => Set<Archetype>();
    public DbSet<InventoryItem> Inventory => Set<InventoryItem>();
    public DbSet<GameServer> Servers => Set<GameServer>();
    public DbSet<Guild> Guilds => Set<Guild>();
    public DbSet<Party> Parties => Set<Party>();
    public DbSet<Membership> Memberships => Set<Membership>();
    public DbSet<QuestType> QuestTypes => Set<QuestType>();
    public DbSet<Quest> Quests => Set<Quest>();
    public DbSet<XpEntry> XpEntries => Set<XpEntry>();
    public DbSet<WebhookCredentialRow> WebhookCredentials => Set<WebhookCredentialRow>();
    public DbSet<Integration> Integrations => Set<Integration>();
    public DbSet<GatheringType> GatheringTypes => Set<GatheringType>();
    public DbSet<Gathering> Gatherings => Set<Gathering>();
    public DbSet<GatheringEnrollment> GatheringEnrollments => Set<GatheringEnrollment>();
    public DbSet<GatheringChallenge> GatheringChallenges => Set<GatheringChallenge>();
    public DbSet<GatheringChallengeAnswer> GatheringChallengeAnswers => Set<GatheringChallengeAnswer>();
    public DbSet<ForumThread> ForumThreads => Set<ForumThread>();
    public DbSet<ForumPost> ForumPosts => Set<ForumPost>();
    public DbSet<SocialNote> SocialNotes => Set<SocialNote>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Hero>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Subject).IsUnique();
            e.HasIndex(x => x.Email);
            e.HasIndex(x => x.Handle);
            e.OwnsOne(x => x.Attributes);
        });

        model.Entity<JobClass>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Slug).IsUnique();
        });

        model.Entity<Archetype>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Slug).IsUnique();
        });

        model.Entity<InventoryItem>(e => e.HasKey(x => x.Id));

        model.Entity<GameServer>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.InviteCode).IsUnique();
        });

        model.Entity<Guild>(e => e.HasKey(x => x.Id));
        model.Entity<Party>(e => e.HasKey(x => x.Id));
        model.Entity<Membership>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.HeroId, x.ServerId }).IsUnique();
        });

        model.Entity<QuestType>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Slug).IsUnique();
            e.OwnsOne(x => x.AttributeHint);
        });

        model.Entity<Quest>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.Source, x.ExternalId }).IsUnique();
        });

        model.Entity<XpEntry>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.IdempotencyKey).IsUnique();
            e.HasIndex(x => x.HeroId);
        });

        model.Entity<WebhookCredentialRow>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Source).IsUnique();
        });

        model.Entity<Integration>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.ServerId, x.SourceSlug }).IsUnique();
            e.HasIndex(x => x.KeyPrefix);
        });

        model.Entity<GatheringType>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Slug);
        });
        model.Entity<Gathering>(e => e.HasKey(x => x.Id));
        model.Entity<GatheringEnrollment>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.GatheringId, x.HeroId }).IsUnique();
        });
        model.Entity<GatheringChallenge>(e => e.HasKey(x => x.Id));
        model.Entity<GatheringChallengeAnswer>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.ChallengeId, x.HeroId }).IsUnique();
        });
        model.Entity<ForumThread>(e => e.HasKey(x => x.Id));
        model.Entity<ForumPost>(e => e.HasKey(x => x.Id));
        model.Entity<SocialNote>(e => e.HasKey(x => x.Id));
    }
}

public sealed class WebhookCredentialRow
{
    public Guid Id { get; init; }
    public required string Source { get; init; }
    public required string Secret { get; set; }
    public Guid? ServerId { get; init; }
}
