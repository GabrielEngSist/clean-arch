using Dev.Time.Tracker.Application.Common;
using Dev.Time.Tracker.Application.Common.Interfaces;
using Dev.Time.Tracker.Application.Ingestion;
using Dev.Time.Tracker.Application.Integrations;
using Dev.Time.Tracker.Domain.Experience;
using Dev.Time.Tracker.Domain.Progression;
using Dev.Time.Tracker.Domain.Quests;
using Dev.Time.Tracker.Domain.World;
using MediatR;

namespace Dev.Time.Tracker.Application.Rpg;

public sealed record IngestEventCommand(
    InboundEventV1 Event,
    Guid? SessionHeroId = null,
    Integration? Integration = null) : IRequest<IngestEventResult>;

public sealed record IngestEventResult(bool Awarded, double HeroXp, double MentorshipXp, double RaidBonus, bool Duplicate);

public sealed class IngestEventHandler : IRequestHandler<IngestEventCommand, IngestEventResult>
{
    private readonly IHeroStore _heroes;
    private readonly IQuestStore _quests;
    private readonly IXpLedger _ledger;
    private readonly IWorldStore _world;
    private readonly IProgressionCatalog _catalog;
    private readonly IMentorshipXpPolicy _mentorship;

    public IngestEventHandler(
        IHeroStore heroes,
        IQuestStore quests,
        IXpLedger ledger,
        IWorldStore world,
        IProgressionCatalog catalog,
        IMentorshipXpPolicy mentorship)
    {
        _heroes = heroes;
        _quests = quests;
        _ledger = ledger;
        _world = world;
        _catalog = catalog;
        _mentorship = mentorship;
    }

    public async Task<IngestEventResult> Handle(IngestEventCommand request, CancellationToken cancellationToken)
    {
        var inbound = request.Event;
        var hero = await _heroes.GetByExternalIdAsync(inbound.HeroExternalId, cancellationToken)
                   ?? throw new ArgumentException($"Herói '{inbound.HeroExternalId}' não encontrado.");

        await EnsureAuthorizedAsync(request, hero, cancellationToken);

        var questType = await _quests.GetTypeBySlugAsync(inbound.QuestType, cancellationToken)
                        ?? throw new ArgumentException($"Tipo de quest '{inbound.QuestType}' não cadastrado.");

        var kind = ParseKind(inbound.Kind) ?? questType.DefaultKind;
        var status = inbound.Status.Equals("completed", StringComparison.OrdinalIgnoreCase)
            ? QuestStatus.Completed
            : QuestStatus.Open;

        Guid? parentId = null;
        if (!string.IsNullOrWhiteSpace(inbound.ParentExternalId))
        {
            var parent = await _quests.GetByExternalAsync(inbound.Source, inbound.ParentExternalId, cancellationToken);
            parentId = parent?.Id;
        }

        var quest = await _quests.GetByExternalAsync(inbound.Source, inbound.ExternalId, cancellationToken)
                    ?? new Quest
                    {
                        Id = Guid.CreateVersion7(),
                        QuestTypeId = questType.Id,
                        Source = inbound.Source.Trim().ToLowerInvariant(),
                        ExternalId = inbound.ExternalId.Trim(),
                        OccurredAt = inbound.OccurredAt
                    };

        quest.HeroId = hero.Id;
        quest.Kind = kind;
        quest.Difficulty = Math.Max(1, inbound.Difficulty);
        quest.ParentQuestId = parentId;
        quest.OccurredAt = inbound.OccurredAt;
        if (hero.ActiveServerId is not null)
        {
            var membership = await _world.GetMembershipAsync(hero.Id, hero.ActiveServerId.Value, cancellationToken);
            quest.PartyId = membership?.PartyId;
        }

        var wasCompleted = quest.Status == QuestStatus.Completed;
        quest.Status = status;
        await _quests.SaveQuestAsync(quest, cancellationToken);

        if (status != QuestStatus.Completed)
        {
            return new IngestEventResult(false, 0, 0, 0, false);
        }

        var key = QuestXpCalculator.IdempotencyKey(inbound.Source, inbound.ExternalId, "completed");
        if (wasCompleted || await _ledger.ExistsAsync(key, cancellationToken))
        {
            return new IngestEventResult(false, 0, 0, 0, true);
        }

        var archetype = await _catalog.GetArchetypeAsync(hero.ArchetypeId, cancellationToken)
                         ?? throw new InvalidOperationException("Arquétipo não encontrado.");
        var xpAmount = QuestXpCalculator.Compute(questType, quest.Difficulty, archetype);
        var source = kind == QuestKind.Sidequest ? XpSource.Sidequest : XpSource.Quest;

        await _ledger.AppendAsync(new XpEntry
        {
            Id = Guid.CreateVersion7(),
            HeroId = hero.Id,
            PartyId = quest.PartyId,
            Source = source,
            Amount = xpAmount,
            IdempotencyKey = key,
            QuestId = quest.Id,
            RecordedAt = DateTimeOffset.UtcNow,
            Note = questType.Slug
        }, cancellationToken);

        var hint = inbound.AttributesHint is null
            ? questType.AttributeHint
            : questType.AttributeHint.Add(new HeroAttributes(
                inbound.AttributesHint.Charisma,
                inbound.AttributesHint.Strength,
                inbound.AttributesHint.Agility,
                inbound.AttributesHint.Intelligence,
                inbound.AttributesHint.Stamina));
        hero.Attributes = hero.Attributes.Add(hint);
        await _heroes.SaveAsync(hero, cancellationToken);

        var raid = 0d;
        if (kind == QuestKind.Boss && quest.PartyId is not null)
        {
            var children = await _quests.ListChildrenAsync(quest.Id, cancellationToken);
            var completedAdds = children.Count(c => c.Status == QuestStatus.Completed);
            if (completedAdds > 0)
            {
                raid = QuestXpCalculator.RaidBonus(xpAmount, completedAdds);
                var party = await _world.GetPartyAsync(quest.PartyId.Value, cancellationToken);
                if (party is not null)
                {
                    party.SharedXp += raid;
                    await _world.SavePartyAsync(party, cancellationToken);
                }
            }
        }

        var mentorshipXp = 0d;
        if (hero.ActiveServerId is not null)
        {
            var leaders = await _world.ListLeadersOfAsync(hero.Id, hero.ActiveServerId.Value, cancellationToken);
            var award = _mentorship.ForQuest(source, kind == QuestKind.Boss, classChanged: false);
            foreach (var leader in leaders)
            {
                var today = await _ledger.MentorshipTodayAsync(leader.HeroId, DateTimeOffset.UtcNow, cancellationToken);
                var remaining = Math.Max(0, _mentorship.DailyCap - today);
                var grant = Math.Min(remaining, award);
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
                    QuestId = quest.Id,
                    RecordedAt = DateTimeOffset.UtcNow,
                    Note = "mentoria"
                }, cancellationToken);
                mentorshipXp += grant;
            }
        }

        return new IngestEventResult(true, xpAmount, mentorshipXp, raid, false);
    }

    private async Task EnsureAuthorizedAsync(IngestEventCommand request, Domain.Heroes.Hero hero, CancellationToken cancellationToken)
    {
        if (request.Integration is not null)
        {
            if (request.Integration.RevokedAt is not null)
            {
                throw new ForbiddenException("Integração revogada.");
            }

            var membership = await _world.GetMembershipAsync(hero.Id, request.Integration.ServerId, cancellationToken)
                              ?? throw new ForbiddenException("Este herói não pertence à organização da integração.");
            if (!IntegrationAccess.HeroInScope(membership, request.Integration))
            {
                throw new ForbiddenException("Este herói não está no escopo (guild/party) desta integração.");
            }

            return;
        }

        if (request.SessionHeroId is null)
        {
            throw new ForbiddenException("Ingestão exige sessão do herói ou API key da organização.");
        }

        if (request.SessionHeroId != hero.Id)
        {
            throw new ForbiddenException("Com sessão, só é possível registrar eventos do próprio herói.");
        }
    }

    private static QuestKind? ParseKind(string? kind)
    {
        if (string.IsNullOrWhiteSpace(kind))
        {
            return null;
        }

        return kind.Trim().ToLowerInvariant() switch
        {
            "mob" => QuestKind.Mob,
            "boss" => QuestKind.Boss,
            "sidequest" => QuestKind.Sidequest,
            _ => throw new ArgumentException($"kind inválido: {kind}")
        };
    }
}
