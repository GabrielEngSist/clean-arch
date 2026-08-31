namespace Dev.Time.Tracker.Domain.Catalog;

public static class WellKnownIds
{
    public static class Jobs
    {
        public static readonly Guid Developer = Guid.Parse("11111111-1111-4111-8111-111111111101");
        public static readonly Guid Specialist = Guid.Parse("11111111-1111-4111-8111-111111111102");
        public static readonly Guid Qa = Guid.Parse("11111111-1111-4111-8111-111111111103");
        public static readonly Guid BusinessAnalyst = Guid.Parse("11111111-1111-4111-8111-111111111104");
        public static readonly Guid Architect = Guid.Parse("11111111-1111-4111-8111-111111111105");
        public static readonly Guid TechLead = Guid.Parse("11111111-1111-4111-8111-111111111106");
        public static readonly Guid SquadLead = Guid.Parse("11111111-1111-4111-8111-111111111107");
        public static readonly Guid Manager = Guid.Parse("11111111-1111-4111-8111-111111111108");
        public static readonly Guid Superintendent = Guid.Parse("11111111-1111-4111-8111-111111111109");
        public static readonly Guid Gerente = Guid.Parse("11111111-1111-4111-8111-111111111110");
    }

    public static class Archetypes
    {
        public static readonly Guid Barbarian = Guid.Parse("22222222-2222-4222-8222-222222222201");
        public static readonly Guid Paladin = Guid.Parse("22222222-2222-4222-8222-222222222202");
        public static readonly Guid Mage = Guid.Parse("22222222-2222-4222-8222-222222222203");
        public static readonly Guid Druid = Guid.Parse("22222222-2222-4222-8222-222222222204");
        public static readonly Guid Monk = Guid.Parse("22222222-2222-4222-8222-222222222205");
        public static readonly Guid Assassin = Guid.Parse("22222222-2222-4222-8222-222222222206");
    }

    public static class QuestTypes
    {
        public static readonly Guid Story = Guid.Parse("33333333-3333-4333-8333-333333333301");
        public static readonly Guid Bug = Guid.Parse("33333333-3333-4333-8333-333333333302");
        public static readonly Guid Epic = Guid.Parse("33333333-3333-4333-8333-333333333303");
        public static readonly Guid Review = Guid.Parse("33333333-3333-4333-8333-333333333304");
        public static readonly Guid Incident = Guid.Parse("33333333-3333-4333-8333-333333333305");
        public static readonly Guid Sidequest = Guid.Parse("33333333-3333-4333-8333-333333333306");
        public static readonly Guid PullRequest = Guid.Parse("33333333-3333-4333-8333-333333333307");
        public static readonly Guid Documentation = Guid.Parse("33333333-3333-4333-8333-333333333308");
    }

    public static class GatheringTypes
    {
        public static readonly Guid Training = Guid.Parse("44444444-4444-4444-8444-444444444401");
        public static readonly Guid Talk = Guid.Parse("44444444-4444-4444-8444-444444444402");
        public static readonly Guid Workshop = Guid.Parse("44444444-4444-4444-8444-444444444403");
        public static readonly Guid Activity = Guid.Parse("44444444-4444-4444-8444-444444444404");
    }
}
