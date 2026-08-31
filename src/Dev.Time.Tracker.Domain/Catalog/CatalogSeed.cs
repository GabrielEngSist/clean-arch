using Dev.Time.Tracker.Domain.Progression;
using Dev.Time.Tracker.Domain.Quests;

namespace Dev.Time.Tracker.Domain.Catalog;

public static class CatalogSeed
{
    public static IReadOnlyList<JobClass> JobClasses { get; } =
    [
        new() { Id = WellKnownIds.Jobs.Developer, Slug = "dev", Name = "Dev", LadderOrder = 10, EvolvesToId = WellKnownIds.Jobs.Specialist },
        new() { Id = WellKnownIds.Jobs.Specialist, Slug = "especialista", Name = "Especialista", LadderOrder = 20, EvolvesToId = WellKnownIds.Jobs.Architect },
        new() { Id = WellKnownIds.Jobs.Qa, Slug = "qa", Name = "QA", LadderOrder = 15, EvolvesToId = WellKnownIds.Jobs.TechLead },
        new() { Id = WellKnownIds.Jobs.BusinessAnalyst, Slug = "analista-de-negocio", Name = "Analista de negócio", LadderOrder = 15, EvolvesToId = WellKnownIds.Jobs.SquadLead },
        new() { Id = WellKnownIds.Jobs.Architect, Slug = "arquiteto", Name = "Arquiteto", LadderOrder = 30, EvolvesToId = WellKnownIds.Jobs.TechLead },
        new() { Id = WellKnownIds.Jobs.TechLead, Slug = "tech-lead", Name = "Tech lead", LadderOrder = 40, EvolvesToId = WellKnownIds.Jobs.SquadLead },
        new() { Id = WellKnownIds.Jobs.SquadLead, Slug = "squad-lead", Name = "Squad lead", LadderOrder = 50, EvolvesToId = WellKnownIds.Jobs.Manager },
        new() { Id = WellKnownIds.Jobs.Manager, Slug = "gestor", Name = "Gestor", LadderOrder = 60, EvolvesToId = WellKnownIds.Jobs.Gerente },
        new() { Id = WellKnownIds.Jobs.Superintendent, Slug = "superintendente", Name = "Superintendente", LadderOrder = 80, EvolvesToId = null },
        new() { Id = WellKnownIds.Jobs.Gerente, Slug = "gerente", Name = "Gerente", LadderOrder = 70, EvolvesToId = WellKnownIds.Jobs.Superintendent }
    ];

    public static IReadOnlyList<Archetype> Archetypes { get; } =
    [
        new()
        {
            Id = WellKnownIds.Archetypes.Barbarian,
            Slug = "barbaro",
            Name = "Bárbaro",
            Kind = ArchetypeKind.Barbarian,
            Description = "Entrega hands-on e throughput.",
            QuestXpWeight = 1.05
        },
        new()
        {
            Id = WellKnownIds.Archetypes.Paladin,
            Slug = "paladino",
            Name = "Paladino",
            Kind = ArchetypeKind.Paladin,
            Description = "Princípios, lead técnico e proteção do time.",
            QuestXpWeight = 1
        },
        new()
        {
            Id = WellKnownIds.Archetypes.Mage,
            Slug = "mago",
            Name = "Mago",
            Kind = ArchetypeKind.Mage,
            Description = "Especialista profundo e arquitetura.",
            QuestXpWeight = 1.1
        },
        new()
        {
            Id = WellKnownIds.Archetypes.Druid,
            Slug = "druida",
            Name = "Druida",
            Kind = ArchetypeKind.Druid,
            Description = "Negócio, produto e contexto.",
            QuestXpWeight = 1
        },
        new()
        {
            Id = WellKnownIds.Archetypes.Monk,
            Slug = "monge",
            Name = "Monge",
            Kind = ArchetypeKind.Monk,
            Description = "Qualidade, processo e disciplina.",
            QuestXpWeight = 1
        },
        new()
        {
            Id = WellKnownIds.Archetypes.Assassin,
            Slug = "assassino",
            Name = "Assassino",
            Kind = ArchetypeKind.Assassin,
            Description = "Incidentes, hotfix e performance.",
            QuestXpWeight = 1.15
        }
    ];

    public static IReadOnlyList<QuestType> QuestTypes { get; } =
    [
        new()
        {
            Id = WellKnownIds.QuestTypes.Story,
            Slug = "story",
            Name = "Story",
            DefaultKind = QuestKind.Mob,
            BaseXp = 40,
            AttributeHint = new HeroAttributes(Agility: 1)
        },
        new()
        {
            Id = WellKnownIds.QuestTypes.Bug,
            Slug = "bug",
            Name = "Bug",
            DefaultKind = QuestKind.Mob,
            BaseXp = 25,
            AttributeHint = new HeroAttributes(Stamina: 1)
        },
        new()
        {
            Id = WellKnownIds.QuestTypes.Epic,
            Slug = "epic",
            Name = "Epic",
            DefaultKind = QuestKind.Boss,
            BaseXp = 200,
            AttributeHint = new HeroAttributes(Strength: 2)
        },
        new()
        {
            Id = WellKnownIds.QuestTypes.Review,
            Slug = "review",
            Name = "Review",
            DefaultKind = QuestKind.Mob,
            BaseXp = 15,
            AttributeHint = new HeroAttributes(Intelligence: 1, Charisma: 1)
        },
        new()
        {
            Id = WellKnownIds.QuestTypes.Incident,
            Slug = "incident",
            Name = "Incidente",
            DefaultKind = QuestKind.Mob,
            BaseXp = 50,
            AttributeHint = new HeroAttributes(Strength: 1, Stamina: 1)
        },
        new()
        {
            Id = WellKnownIds.QuestTypes.Sidequest,
            Slug = "sidequest",
            Name = "Sidequest",
            DefaultKind = QuestKind.Sidequest,
            BaseXp = 30,
            AttributeHint = new HeroAttributes(Intelligence: 1)
        },
        new()
        {
            Id = WellKnownIds.QuestTypes.PullRequest,
            Slug = "pull-request",
            Name = "Pull request",
            DefaultKind = QuestKind.Mob,
            BaseXp = 20,
            AttributeHint = new HeroAttributes(Intelligence: 1, Agility: 1)
        },
        new()
        {
            Id = WellKnownIds.QuestTypes.Documentation,
            Slug = "documentacao",
            Name = "Revisão de documentação",
            DefaultKind = QuestKind.Mob,
            BaseXp = 18,
            AttributeHint = new HeroAttributes(Intelligence: 1, Charisma: 1)
        }
    ];

    public static IReadOnlyList<Domain.Community.GatheringType> GatheringTypes { get; } =
    [
        new()
        {
            Id = WellKnownIds.GatheringTypes.Training,
            Slug = "treinamento",
            Name = "Treinamento",
            Kind = Domain.Community.GatheringKind.Mandatory,
            AttendanceXp = 40,
            OrganizerXp = 60
        },
        new()
        {
            Id = WellKnownIds.GatheringTypes.Talk,
            Slug = "palestra",
            Name = "Palestra",
            Kind = Domain.Community.GatheringKind.Mandatory,
            AttendanceXp = 35,
            OrganizerXp = 55
        },
        new()
        {
            Id = WellKnownIds.GatheringTypes.Workshop,
            Slug = "workshop",
            Name = "Workshop",
            Kind = Domain.Community.GatheringKind.Optional,
            AttendanceXp = 50,
            OrganizerXp = 80
        },
        new()
        {
            Id = WellKnownIds.GatheringTypes.Activity,
            Slug = "atividade",
            Name = "Atividade",
            Kind = Domain.Community.GatheringKind.Optional,
            AttendanceXp = 25,
            OrganizerXp = 40
        }
    ];
}
