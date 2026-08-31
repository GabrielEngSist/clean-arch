using Dev.Time.Tracker.Application.Rpg;
using Dev.Time.Tracker.Domain.Quests;

namespace Dev.Time.Tracker.Api;

public static class RpgMapper
{
    public static object Sheet(HeroSheet sheet) => new
    {
        hero = new
        {
            sheet.Hero.Id,
            sheet.Hero.DisplayName,
            sheet.Hero.Email,
            sheet.Hero.Handle,
            attributes = new
            {
                sheet.Hero.Attributes.Charisma,
                sheet.Hero.Attributes.Strength,
                sheet.Hero.Attributes.Agility,
                sheet.Hero.Attributes.Intelligence,
                sheet.Hero.Attributes.Stamina
            }
        },
        job = new { sheet.Job.Slug, sheet.Job.Name, sheet.Job.EvolvesToId },
        archetype = new { sheet.Archetype.Slug, sheet.Archetype.Name, sheet.Archetype.Description },
        totalXp = sheet.TotalXp,
        ranking = RankingResponse.From(sheet.Ranking),
        recentXp = sheet.RecentXp.Select(x => new
        {
            x.Amount,
            source = x.Source.ToString(),
            x.Note,
            x.RecordedAt
        }),
        inventory = sheet.Inventory.Select(i => new { i.Id, i.Name, i.Kind, i.EarnedOn, i.Issuer, reviewStatus = i.ReviewStatus.ToString() }),
        server = sheet.Server is null ? null : new { sheet.Server.Id, sheet.Server.Name, sheet.Server.InviteCode },
        guild = sheet.Guild is null ? null : new { sheet.Guild.Id, sheet.Guild.Name },
        party = sheet.Party is null ? null : new { sheet.Party.Id, sheet.Party.Name, sheet.Party.SharedXp },
        sheet.IsPartyLeader,
        sheet.IsGuildLeader,
        sheet.IsServerOwner,
        sheet.IsModerator
    };

    public static object QuestType(QuestType type) => new
    {
        type.Id,
        type.Slug,
        type.Name,
        kind = type.DefaultKind.ToString(),
        type.BaseXp,
        attributes = new
        {
            type.AttributeHint.Charisma,
            type.AttributeHint.Strength,
            type.AttributeHint.Agility,
            type.AttributeHint.Intelligence,
            type.AttributeHint.Stamina
        }
    };
}
