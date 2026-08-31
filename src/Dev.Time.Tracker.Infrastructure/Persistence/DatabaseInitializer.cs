using Dev.Time.Tracker.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Dev.Time.Tracker.Infrastructure.Persistence;

public sealed class DatabaseInitializer : IHostedService
{
    private readonly IServiceScopeFactory _scopes;

    public DatabaseInitializer(IServiceScopeFactory scopes) => _scopes = scopes;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TrackerDbContext>();
        await db.Database.EnsureCreatedAsync(cancellationToken);

        await db.Database.ExecuteSqlRawAsync(
            """ALTER TABLE "Memberships" ADD COLUMN IF NOT EXISTS "IsModerator" boolean NOT NULL DEFAULT false""",
            cancellationToken);
        await db.Database.ExecuteSqlRawAsync(
            """ALTER TABLE "Inventory" ADD COLUMN IF NOT EXISTS "ReviewStatus" integer NOT NULL DEFAULT 2""",
            cancellationToken);
        await db.Database.ExecuteSqlRawAsync(
            """ALTER TABLE "Inventory" ADD COLUMN IF NOT EXISTS "LeaderReviewedByHeroId" uuid""",
            cancellationToken);
        await db.Database.ExecuteSqlRawAsync(
            """ALTER TABLE "Inventory" ADD COLUMN IF NOT EXISTS "HrReviewedByHeroId" uuid""",
            cancellationToken);

        await EnsureTable(db, """
            CREATE TABLE IF NOT EXISTS "Integrations" (
                "Id" uuid NOT NULL,
                "ServerId" uuid NOT NULL,
                "GuildId" uuid,
                "PartyId" uuid,
                "Name" text NOT NULL,
                "SourceSlug" text NOT NULL,
                "KeyPrefix" text NOT NULL,
                "KeyHash" text NOT NULL,
                "Secret" text NOT NULL,
                "CreatedByHeroId" uuid NOT NULL,
                "CreatedAt" timestamptz NOT NULL,
                "RevokedAt" timestamptz,
                CONSTRAINT "PK_Integrations" PRIMARY KEY ("Id")
            )
            """, cancellationToken);
        await db.Database.ExecuteSqlRawAsync(
            """CREATE UNIQUE INDEX IF NOT EXISTS "IX_Integrations_ServerId_SourceSlug" ON "Integrations" ("ServerId", "SourceSlug")""",
            cancellationToken);
        await db.Database.ExecuteSqlRawAsync(
            """CREATE INDEX IF NOT EXISTS "IX_Integrations_KeyPrefix" ON "Integrations" ("KeyPrefix")""",
            cancellationToken);

        await EnsureTable(db, """
            CREATE TABLE IF NOT EXISTS "GatheringTypes" (
                "Id" uuid NOT NULL,
                "ServerId" uuid,
                "Slug" text NOT NULL,
                "Name" text NOT NULL,
                "Kind" integer NOT NULL,
                "AttendanceXp" double precision NOT NULL,
                "OrganizerXp" double precision NOT NULL,
                CONSTRAINT "PK_GatheringTypes" PRIMARY KEY ("Id")
            )
            """, cancellationToken);
        await EnsureTable(db, """
            CREATE TABLE IF NOT EXISTS "Gatherings" (
                "Id" uuid NOT NULL,
                "ServerId" uuid NOT NULL,
                "TypeId" uuid NOT NULL,
                "Title" text NOT NULL,
                "Description" text,
                "StartsAt" timestamptz NOT NULL,
                "CreatedByHeroId" uuid NOT NULL,
                "Status" integer NOT NULL,
                "SettledAt" timestamptz,
                CONSTRAINT "PK_Gatherings" PRIMARY KEY ("Id")
            )
            """, cancellationToken);
        await EnsureTable(db, """
            CREATE TABLE IF NOT EXISTS "GatheringEnrollments" (
                "Id" uuid NOT NULL,
                "GatheringId" uuid NOT NULL,
                "HeroId" uuid NOT NULL,
                "Role" integer NOT NULL,
                "Rating" integer,
                CONSTRAINT "PK_GatheringEnrollments" PRIMARY KEY ("Id")
            )
            """, cancellationToken);
        await EnsureTable(db, """
            CREATE TABLE IF NOT EXISTS "GatheringChallenges" (
                "Id" uuid NOT NULL,
                "GatheringId" uuid NOT NULL,
                "Prompt" text NOT NULL,
                "ExtraXp" double precision NOT NULL,
                CONSTRAINT "PK_GatheringChallenges" PRIMARY KEY ("Id")
            )
            """, cancellationToken);
        await EnsureTable(db, """
            CREATE TABLE IF NOT EXISTS "GatheringChallengeAnswers" (
                "Id" uuid NOT NULL,
                "ChallengeId" uuid NOT NULL,
                "HeroId" uuid NOT NULL,
                "Body" text NOT NULL,
                "Awarded" boolean NOT NULL,
                CONSTRAINT "PK_GatheringChallengeAnswers" PRIMARY KEY ("Id")
            )
            """, cancellationToken);
        await EnsureTable(db, """
            CREATE TABLE IF NOT EXISTS "ForumThreads" (
                "Id" uuid NOT NULL,
                "ServerId" uuid NOT NULL,
                "Kind" integer NOT NULL,
                "Title" text NOT NULL,
                "Body" text NOT NULL,
                "CreatedByHeroId" uuid NOT NULL,
                "RelatedQuestId" uuid,
                "Status" integer NOT NULL,
                "SolvedByHeroId" uuid,
                "CreatedAt" timestamptz NOT NULL,
                CONSTRAINT "PK_ForumThreads" PRIMARY KEY ("Id")
            )
            """, cancellationToken);
        await EnsureTable(db, """
            CREATE TABLE IF NOT EXISTS "ForumPosts" (
                "Id" uuid NOT NULL,
                "ThreadId" uuid NOT NULL,
                "HeroId" uuid NOT NULL,
                "Body" text NOT NULL,
                "CreatedAt" timestamptz NOT NULL,
                CONSTRAINT "PK_ForumPosts" PRIMARY KEY ("Id")
            )
            """, cancellationToken);
        await EnsureTable(db, """
            CREATE TABLE IF NOT EXISTS "SocialNotes" (
                "Id" uuid NOT NULL,
                "ServerId" uuid NOT NULL,
                "FromHeroId" uuid NOT NULL,
                "ToHeroId" uuid NOT NULL,
                "Kind" integer NOT NULL,
                "Message" text NOT NULL,
                "CreatedAt" timestamptz NOT NULL,
                CONSTRAINT "PK_SocialNotes" PRIMARY KEY ("Id")
            )
            """, cancellationToken);

        foreach (var job in CatalogSeed.JobClasses)
        {
            if (!await db.JobClasses.AnyAsync(x => x.Id == job.Id, cancellationToken))
            {
                db.JobClasses.Add(job);
            }
        }

        foreach (var archetype in CatalogSeed.Archetypes)
        {
            if (!await db.Archetypes.AnyAsync(x => x.Id == archetype.Id, cancellationToken))
            {
                db.Archetypes.Add(archetype);
            }
        }

        foreach (var type in CatalogSeed.QuestTypes)
        {
            if (!await db.QuestTypes.AnyAsync(x => x.Id == type.Id, cancellationToken))
            {
                db.QuestTypes.Add(type);
            }
        }

        foreach (var type in CatalogSeed.GatheringTypes)
        {
            if (!await db.GatheringTypes.AnyAsync(x => x.Id == type.Id, cancellationToken))
            {
                db.GatheringTypes.Add(type);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static Task<int> EnsureTable(TrackerDbContext db, string sql, CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlRawAsync(sql, cancellationToken);

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
