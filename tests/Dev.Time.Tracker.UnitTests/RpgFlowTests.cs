using Dev.Time.Tracker.Application.Common;
using Dev.Time.Tracker.Application.Ingestion;
using Dev.Time.Tracker.Application.Integrations;
using Dev.Time.Tracker.Application.Rpg;
using Dev.Time.Tracker.Domain.Catalog;
using Dev.Time.Tracker.Domain.Experience;
using Dev.Time.Tracker.Infrastructure.Auth;
using Dev.Time.Tracker.Infrastructure.Persistence;

namespace Dev.Time.Tracker.UnitTests;

public sealed class RpgFlowTests
{
    private static InMemoryRpgStore CreateStore() => new();

    [Fact]
    public async Task Hero_can_exist_without_server_and_earn_hours_xp()
    {
        var store = CreateStore();
        var hero = await new EnsureHeroHandler(store, store).Handle(
            new EnsureHeroCommand("dev:ada@example.com", "Ada", "ada@example.com", "ada", "dev", "mago"),
            CancellationToken.None);

        Assert.Null(hero.ActiveServerId);

        var award = await new RecordHoursXpHandler(store, store, new HoursXpCalculator()).Handle(
            new RecordHoursXpCommand(hero.Id, new DateOnly(2020, 1, 1), new DateOnly(2020, 12, 31), 2500, 100),
            CancellationToken.None);

        Assert.False(award.Duplicate);
        Assert.Equal(250_000, award.TotalXp);
        Assert.Equal("Fanático", award.Title);

        var again = await new RecordHoursXpHandler(store, store, new HoursXpCalculator()).Handle(
            new RecordHoursXpCommand(hero.Id, new DateOnly(2020, 1, 1), new DateOnly(2020, 12, 31), 2500, 100),
            CancellationToken.None);
        Assert.True(again.Duplicate);
        Assert.Equal(250_000, await store.SumByHeroAsync(hero.Id, CancellationToken.None));
    }

    [Fact]
    public async Task Completing_a_quest_awards_xp_once_and_mentorship_to_party_lead()
    {
        var store = CreateStore();
        var lead = await new EnsureHeroHandler(store, store).Handle(
            new EnsureHeroCommand("lead", "Lead", "lead@x.com", "lead", "tech-lead", "paladino"),
            CancellationToken.None);
        var server = await new CreateServerHandler(store, store).Handle(new CreateServerCommand(lead.Id, "Acme"), CancellationToken.None);
        var guild = await new CreateGuildHandler(store).Handle(new CreateGuildCommand(lead.Id, server.Id, "Engenharia", null), CancellationToken.None);
        var party = await new CreatePartyHandler(store).Handle(new CreatePartyCommand(lead.Id, guild.Id, "Squad A"), CancellationToken.None);
        await new AssignMembershipHandler(store).Handle(
            new AssignMembershipCommand(lead.Id, lead.Id, server.Id, guild.Id, party.Id, true, true),
            CancellationToken.None);

        var hero = await new EnsureHeroHandler(store, store).Handle(
            new EnsureHeroCommand("dev:bob", "Bob", "bob@x.com", "bob", "dev", "barbaro"),
            CancellationToken.None);
        await new JoinServerHandler(store, store).Handle(
            new JoinServerCommand(hero.Id, server.InviteCode, guild.Id, party.Id),
            CancellationToken.None);

        var ingest = new IngestEventHandler(store, store, store, store, store, new CooperativeMentorshipXpPolicy());
        var evt = new InboundEventV1
        {
            Source = "custom",
            ExternalId = "PROJ-1",
            HeroExternalId = "bob@x.com",
            QuestType = "story",
            Kind = "mob",
            Difficulty = 2,
            Status = "completed",
            OccurredAt = DateTimeOffset.UtcNow
        };

        var first = await ingest.Handle(new IngestEventCommand(evt, hero.Id), CancellationToken.None);
        Assert.True(first.Awarded);
        Assert.True(first.HeroXp > 0);
        Assert.True(first.MentorshipXp > 0);

        var second = await ingest.Handle(new IngestEventCommand(evt, hero.Id), CancellationToken.None);
        Assert.True(second.Duplicate);
        Assert.False(second.Awarded);
    }

    [Fact]
    public void Quest_xp_scales_with_difficulty_and_archetype()
    {
        var type = CatalogSeed.QuestTypes.First(t => t.Slug == "story");
        var mage = CatalogSeed.Archetypes.First(a => a.Slug == "mago");
        var xp = QuestXpCalculator.Compute(type, 2, mage);
        Assert.Equal(Math.Round(40 * 2 * 1.1, 2), xp);
    }

    [Fact]
    public void Mentorship_policy_never_copies_report_xp()
    {
        var policy = new CooperativeMentorshipXpPolicy();
        Assert.Equal(5, policy.ForQuest(XpSource.Quest, false, false));
        Assert.Equal(15, policy.ForQuest(XpSource.Quest, true, false));
        Assert.Equal(50, policy.ForQuest(XpSource.Quest, false, true));
        Assert.Equal(100, policy.DailyCap);
    }

    [Fact]
    public async Task Session_ingest_cannot_award_another_hero()
    {
        var store = CreateStore();
        var ada = await new EnsureHeroHandler(store, store).Handle(
            new EnsureHeroCommand("ada", "Ada", "ada@x.com", "ada", "dev", "mago"),
            CancellationToken.None);
        var bob = await new EnsureHeroHandler(store, store).Handle(
            new EnsureHeroCommand("bob", "Bob", "bob@x.com", "bob", "dev", "barbaro"),
            CancellationToken.None);
        var ingest = new IngestEventHandler(store, store, store, store, store, new CooperativeMentorshipXpPolicy());
        var evt = new InboundEventV1
        {
            Source = "manual",
            ExternalId = "SELF-1",
            HeroExternalId = "bob@x.com",
            QuestType = "story",
            Status = "completed",
            OccurredAt = DateTimeOffset.UtcNow
        };

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            ingest.Handle(new IngestEventCommand(evt, ada.Id), CancellationToken.None));
    }

    [Fact]
    public async Task Server_integration_credits_member_and_rejects_other_server()
    {
        var store = CreateStore();
        var (lead, server, _, _, _) = await SeedOrgAsync(store);
        var outsider = await new EnsureHeroHandler(store, store).Handle(
            new EnsureHeroCommand("eve", "Eve", "eve@x.com", "eve", "dev", "mago"),
            CancellationToken.None);
        await new CreateServerHandler(store, store).Handle(new CreateServerCommand(outsider.Id, "OtherCo"), CancellationToken.None);

        var created = await new CreateIntegrationHandler(store, store).Handle(
            new CreateIntegrationCommand(lead.Id, server.Id, "Jira", "jira", null, null),
            CancellationToken.None);
        var ingest = new IngestEventHandler(store, store, store, store, store, new CooperativeMentorshipXpPolicy());
        var memberEvt = EventFor("bob@x.com", "ORG-1");
        var ok = await ingest.Handle(new IngestEventCommand(memberEvt, null, created.Integration), CancellationToken.None);
        Assert.True(ok.Awarded);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            ingest.Handle(
                new IngestEventCommand(EventFor("eve@x.com", "ORG-2"), null, created.Integration),
                CancellationToken.None));
    }

    [Fact]
    public async Task Party_integration_rejects_same_company_other_party()
    {
        var store = CreateStore();
        var (lead, server, guild, partyA, _) = await SeedOrgAsync(store);
        var partyB = await new CreatePartyHandler(store).Handle(new CreatePartyCommand(lead.Id, guild.Id, "Squad B"), CancellationToken.None);
        var cara = await new EnsureHeroHandler(store, store).Handle(
            new EnsureHeroCommand("cara", "Cara", "cara@x.com", "cara", "dev", "mago"),
            CancellationToken.None);
        await new JoinServerHandler(store, store).Handle(
            new JoinServerCommand(cara.Id, server.InviteCode, guild.Id, partyB.Id),
            CancellationToken.None);

        var created = await new CreateIntegrationHandler(store, store).Handle(
            new CreateIntegrationCommand(lead.Id, server.Id, "GitHub", "github", null, partyA.Id),
            CancellationToken.None);
        var ingest = new IngestEventHandler(store, store, store, store, store, new CooperativeMentorshipXpPolicy());
        var ok = await ingest.Handle(
            new IngestEventCommand(EventFor("bob@x.com", "P-1"), null, created.Integration),
            CancellationToken.None);
        Assert.True(ok.Awarded);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            ingest.Handle(
                new IngestEventCommand(EventFor("cara@x.com", "P-2"), null, created.Integration),
                CancellationToken.None));
    }

    [Fact]
    public async Task Integration_hmac_and_bearer_are_accepted()
    {
        var store = CreateStore();
        var (lead, server, _, _, _) = await SeedOrgAsync(store);
        var created = await new CreateIntegrationHandler(store, store).Handle(
            new CreateIntegrationCommand(lead.Id, server.Id, "Custom", "custom", null, null),
            CancellationToken.None);
        var auth = new HmacWebhookAuthenticator(store);
        const string body = "{\"schema\":\"devtracker.event.v1\"}";
        var hex = Convert.ToHexString(System.Security.Cryptography.HMACSHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(created.ApiKey),
            System.Text.Encoding.UTF8.GetBytes(body))).ToLowerInvariant();

        var hmac = await auth.AuthenticateAsync(created.Integration.Id, null, $"sha256={hex}", body, CancellationToken.None);
        Assert.NotNull(hmac);
        var bearer = await auth.AuthenticateAsync(
            created.Integration.Id,
            $"Bearer {created.ApiKey}",
            null,
            body,
            CancellationToken.None);
        Assert.NotNull(bearer);
        Assert.NotNull(await auth.AuthenticateBearerAsync($"Bearer {created.ApiKey}", CancellationToken.None));
        Assert.Null(await auth.AuthenticateAsync(created.Integration.Id, null, "sha256=deadbeef", body, CancellationToken.None));
    }

    [Fact]
    public async Task Owner_can_create_integration_member_cannot()
    {
        var store = CreateStore();
        var (lead, server, _, _, bob) = await SeedOrgAsync(store);
        var create = new CreateIntegrationHandler(store, store);
        var owner = await create.Handle(
            new CreateIntegrationCommand(lead.Id, server.Id, "Jira", "jira", null, null),
            CancellationToken.None);
        Assert.StartsWith("dtrk_", owner.ApiKey);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            create.Handle(
                new CreateIntegrationCommand(bob.Id, server.Id, "GitHub", "github", null, null),
                CancellationToken.None));
    }

    [Fact]
    public void Parser_rejects_unknown_schema()
    {
        var parser = new InboundEventParser();
        var json = """{"schema":"v0","source":"x","externalId":"1","heroExternalId":"a","questType":"story","status":"completed"}""";
        Assert.False(parser.TryParseEvent(json, out _, out var error));
        Assert.Contains("devtracker.event.v1", error);
    }

    private static InboundEventV1 EventFor(string heroExternalId, string externalId) => new()
    {
        Source = "custom",
        ExternalId = externalId,
        HeroExternalId = heroExternalId,
        QuestType = "story",
        Kind = "mob",
        Difficulty = 1,
        Status = "completed",
        OccurredAt = DateTimeOffset.UtcNow
    };

    private static async Task<(Domain.Heroes.Hero Lead, Domain.World.GameServer Server, Domain.World.Guild Guild, Domain.World.Party Party, Domain.Heroes.Hero Member)> SeedOrgAsync(InMemoryRpgStore store)
    {
        var lead = await new EnsureHeroHandler(store, store).Handle(
            new EnsureHeroCommand("lead", "Lead", "lead@x.com", "lead", "tech-lead", "paladino"),
            CancellationToken.None);
        var server = await new CreateServerHandler(store, store).Handle(new CreateServerCommand(lead.Id, "Acme"), CancellationToken.None);
        var guild = await new CreateGuildHandler(store).Handle(new CreateGuildCommand(lead.Id, server.Id, "Engenharia", null), CancellationToken.None);
        var party = await new CreatePartyHandler(store).Handle(new CreatePartyCommand(lead.Id, guild.Id, "Squad A"), CancellationToken.None);
        await new AssignMembershipHandler(store).Handle(
            new AssignMembershipCommand(lead.Id, lead.Id, server.Id, guild.Id, party.Id, true, true),
            CancellationToken.None);

        var member = await new EnsureHeroHandler(store, store).Handle(
            new EnsureHeroCommand("dev:bob", "Bob", "bob@x.com", "bob", "dev", "barbaro"),
            CancellationToken.None);
        await new JoinServerHandler(store, store).Handle(
            new JoinServerCommand(member.Id, server.InviteCode, guild.Id, party.Id),
            CancellationToken.None);
        return (lead, server, guild, party, member);
    }
}
