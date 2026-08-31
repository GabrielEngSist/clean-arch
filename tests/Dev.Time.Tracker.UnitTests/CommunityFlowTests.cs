using Dev.Time.Tracker.Application.Community;
using Dev.Time.Tracker.Application.Rpg;
using Dev.Time.Tracker.Domain.Catalog;
using Dev.Time.Tracker.Domain.Community;
using Dev.Time.Tracker.Domain.Progression;
using Dev.Time.Tracker.Infrastructure.Persistence;

namespace Dev.Time.Tracker.UnitTests;

public sealed class CommunityFlowTests
{
    private static async Task<(InMemoryRpgStore Store, Domain.Heroes.Hero Lead, Domain.Heroes.Hero Member)> SeedAsync()
    {
        var store = new InMemoryRpgStore();
        var lead = await new EnsureHeroHandler(store, store).Handle(
            new EnsureHeroCommand("lead", "Lead", "lead@x.com", "lead", "tech-lead", "paladino"),
            CancellationToken.None);
        var server = await new CreateServerHandler(store, store).Handle(new CreateServerCommand(lead.Id, "Acme"), CancellationToken.None);
        var guild = await new CreateGuildHandler(store).Handle(new CreateGuildCommand(lead.Id, server.Id, "Engenharia", null), CancellationToken.None);
        var party = await new CreatePartyHandler(store).Handle(new CreatePartyCommand(lead.Id, guild.Id, "Squad A"), CancellationToken.None);
        await new AssignMembershipHandler(store).Handle(
            new AssignMembershipCommand(lead.Id, lead.Id, server.Id, guild.Id, party.Id, true, true, true),
            CancellationToken.None);

        var member = await new EnsureHeroHandler(store, store).Handle(
            new EnsureHeroCommand("dev:bob", "Bob", "bob@x.com", "bob", "dev", "barbaro"),
            CancellationToken.None);
        await new JoinServerHandler(store, store).Handle(
            new JoinServerCommand(member.Id, server.InviteCode, guild.Id, party.Id),
            CancellationToken.None);
        return (store, lead, member);
    }

    [Fact]
    public async Task Tip_grants_charisma_to_both_heroes()
    {
        var (store, lead, member) = await SeedAsync();
        await new SendSocialHandler(store, store, store, store, store).Handle(
            new SendSocialCommand(lead.Id, member.Id, SocialKind.Tip, "Revise PRs menores primeiro"),
            CancellationToken.None);

        var bob = await store.GetByIdAsync(member.Id, CancellationToken.None);
        var ada = await store.GetByIdAsync(lead.Id, CancellationToken.None);
        Assert.True(bob!.Attributes.Charisma >= 1);
        Assert.True(ada!.Attributes.Charisma >= 1);
        Assert.True(await store.SumByHeroAsync(member.Id, CancellationToken.None) >= 5);
    }

    [Fact]
    public async Task Event_pays_fixed_xp_and_organizer_scales_with_rating()
    {
        var (store, lead, member) = await SeedAsync();
        var gathering = await new CreateGatheringHandler(store, store).Handle(
            new CreateGatheringCommand(
                lead.Id,
                WellKnownIds.GatheringTypes.Workshop,
                "Workshop testes",
                null,
                DateTimeOffset.UtcNow,
                ["Como você testa?"],
                20),
            CancellationToken.None);
        await new JoinGatheringHandler(store, store).Handle(new JoinGatheringCommand(member.Id, gathering.Id), CancellationToken.None);
        await new RateGatheringHandler(store, store).Handle(new RateGatheringCommand(member.Id, gathering.Id, 5), CancellationToken.None);

        var challenges = await store.ListChallengesAsync(gathering.Id, CancellationToken.None);
        await new AnswerGatheringChallengeHandler(store, store, store).Handle(
            new AnswerGatheringChallengeCommand(member.Id, challenges[0].Id, "Com testes de contrato"),
            CancellationToken.None);

        await new SettleGatheringHandler(store, store, store).Handle(
            new SettleGatheringCommand(lead.Id, gathering.Id),
            CancellationToken.None);

        Assert.True(await store.SumByHeroAsync(member.Id, CancellationToken.None) >= 50 + 20);
        Assert.True(await store.SumByHeroAsync(lead.Id, CancellationToken.None) >= 50);
    }

    [Fact]
    public async Task Public_challenge_pays_discuss_and_solver()
    {
        var (store, lead, member) = await SeedAsync();
        var thread = await new CreateForumThreadHandler(store, store).Handle(
            new CreateForumThreadCommand(lead.Id, ForumThreadKind.Challenge, "Pipeline vermelha", "Como debugar o CI?", null),
            CancellationToken.None);
        await new ReplyForumHandler(store, store, store).Handle(
            new ReplyForumCommand(member.Id, thread.Id, "Cache do NuGet estava corrompido"),
            CancellationToken.None);
        await new SolveForumHandler(store, store, store).Handle(
            new SolveForumCommand(member.Id, thread.Id),
            CancellationToken.None);

        Assert.Equal(92, await store.SumByHeroAsync(member.Id, CancellationToken.None));
        Assert.Equal(0, await store.SumByHeroAsync(lead.Id, CancellationToken.None));
    }

    [Fact]
    public async Task Certificate_goes_leader_then_hr()
    {
        var (store, lead, member) = await SeedAsync();
        var item = await new AddInventoryItemHandler(store, store).Handle(
            new AddInventoryItemCommand(member.Id, "CKA", "certification", null, "CNCF"),
            CancellationToken.None);
        Assert.Equal(CertificateReviewStatus.PendingLeader, item.ReviewStatus);

        var afterLead = await new ReviewCertificateHandler(store, store, store).Handle(
            new ReviewCertificateCommand(lead.Id, item.Id, true),
            CancellationToken.None);
        Assert.Equal(CertificateReviewStatus.PendingHr, afterLead.ReviewStatus);

        var afterHr = await new ReviewCertificateHandler(store, store, store).Handle(
            new ReviewCertificateCommand(lead.Id, item.Id, true),
            CancellationToken.None);
        Assert.Equal(CertificateReviewStatus.Approved, afterHr.ReviewStatus);
    }
}
