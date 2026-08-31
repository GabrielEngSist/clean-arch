using Dev.Time.Tracker.Application.Rpg;
using Dev.Time.Tracker.Domain.Progression;
using Dev.Time.Tracker.Domain.Quests;
using Dev.Time.Tracker.Infrastructure.Auth;
using MediatR;

namespace Dev.Time.Tracker.Api;

public static class RpgEndpoints
{
    public static WebApplication MapRpgEndpoints(this WebApplication app)
    {
        app.MapGet("/api/catalog", CatalogAsync);
        app.MapGet("/api/heroes/me", MeSheetAsync);
        app.MapPost("/api/heroes/me/job", ChangeJobAsync);
        app.MapPost("/api/heroes/me/inventory", AddItemAsync);
        app.MapPost("/api/heroes/me/hours-xp", RecordHoursAsync);
        app.MapPost("/api/servers", CreateServerAsync);
        app.MapPost("/api/servers/join", JoinAsync);
        app.MapGet("/api/world", WorldAsync);
        app.MapPost("/api/guilds", CreateGuildAsync);
        app.MapPost("/api/parties", CreatePartyAsync);
        app.MapGet("/api/parties/{partyId:guid}", PartyAsync);
        app.MapPost("/api/memberships", AssignAsync);
        app.MapPost("/api/quest-types", CreateQuestTypeAsync);
        return app;
    }

    private static async Task<IResult> CatalogAsync(ISender sender, CancellationToken cancellationToken)
    {
        var catalog = await sender.Send(new GetCatalogQuery(), cancellationToken);
        return Results.Ok(new
        {
            jobs = catalog.Jobs.Select(j => new { j.Id, j.Slug, j.Name, j.LadderOrder, j.EvolvesToId }),
            archetypes = catalog.Archetypes.Select(a => new { a.Id, a.Slug, a.Name, a.Description, kind = a.Kind.ToString(), a.QuestXpWeight }),
            questTypes = catalog.QuestTypes.Select(RpgMapper.QuestType)
        });
    }

    private static async Task<IResult> MeSheetAsync(ISender sender, SessionSigner signer, HttpContext http, CancellationToken cancellationToken)
    {
        try
        {
            var sheet = await sender.Send(new GetHeroSheetQuery(CurrentHero.Require(http, signer)), cancellationToken);
            return sheet is null ? Results.NotFound() : Results.Ok(RpgMapper.Sheet(sheet));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Results.Json(new { error = ex.Message }, statusCode: 401);
        }
    }

    private static async Task<IResult> ChangeJobAsync(
        ChangeJobRequest body,
        ISender sender,
        SessionSigner signer,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        try
        {
            var job = await sender.Send(new ChangeJobClassCommand(CurrentHero.Require(http, signer), body.JobSlug), cancellationToken);
            return Results.Ok(new { job.Slug, job.Name });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Results.Json(new { error = ex.Message }, statusCode: 401);
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { error = ex.Message });
        }
    }

    private static async Task<IResult> AddItemAsync(
        InventoryRequest body,
        ISender sender,
        SessionSigner signer,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        try
        {
            var item = await sender.Send(new AddInventoryItemCommand(
                CurrentHero.Require(http, signer),
                body.Name,
                body.Kind ?? "certification",
                body.EarnedOn,
                body.Issuer), cancellationToken);
            return Results.Ok(new { item.Id, item.Name, item.Kind, item.EarnedOn, item.Issuer });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Results.Json(new { error = ex.Message }, statusCode: 401);
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { error = ex.Message });
        }
    }

    private static async Task<IResult> RecordHoursAsync(
        HoursXpRequest body,
        ISender sender,
        SessionSigner signer,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await sender.Send(new RecordHoursXpCommand(
                CurrentHero.Require(http, signer),
                body.Start,
                body.End,
                body.Hours,
                body.XpPerHour), cancellationToken);
            return Results.Ok(new { result.TotalXp, result.Title, result.Duplicate });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Results.Json(new { error = ex.Message }, statusCode: 401);
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { error = ex.Message });
        }
    }

    private static async Task<IResult> CreateServerAsync(
        NameRequest body,
        ISender sender,
        SessionSigner signer,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        try
        {
            var server = await sender.Send(new CreateServerCommand(CurrentHero.Require(http, signer), body.Name), cancellationToken);
            return Results.Ok(new { server.Id, server.Name, server.InviteCode, server.IndividualLeaderboardEnabled });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Results.Json(new { error = ex.Message }, statusCode: 401);
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { error = ex.Message });
        }
    }

    private static async Task<IResult> JoinAsync(
        JoinRequest body,
        ISender sender,
        SessionSigner signer,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        try
        {
            var membership = await sender.Send(new JoinServerCommand(
                CurrentHero.Require(http, signer),
                body.InviteCode,
                body.GuildId,
                body.PartyId), cancellationToken);
            return Results.Ok(new { membership.ServerId, membership.GuildId, membership.PartyId });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Results.Json(new { error = ex.Message }, statusCode: 401);
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { error = ex.Message });
        }
    }

    private static async Task<IResult> WorldAsync(ISender sender, SessionSigner signer, HttpContext http, CancellationToken cancellationToken)
    {
        try
        {
            var world = await sender.Send(new ListWorldQuery(CurrentHero.Require(http, signer)), cancellationToken);
            if (world is null)
            {
                return Results.Ok(new { server = (object?)null });
            }

            return Results.Ok(new
            {
                server = new { world.Server.Id, world.Server.Name, world.Server.InviteCode, world.Server.IndividualLeaderboardEnabled, world.Server.OwnerHeroId },
                guilds = world.Guilds.Select(g => new { g.Id, g.Name, g.ParentGuildId }),
                parties = world.Parties.Select(p => new { p.Id, p.GuildId, p.Name, p.SharedXp }),
                membership = new { world.Membership.GuildId, world.Membership.PartyId, world.Membership.IsPartyLeader, world.Membership.IsGuildLeader, world.Membership.IsModerator }
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Results.Json(new { error = ex.Message }, statusCode: 401);
        }
    }

    private static async Task<IResult> CreateGuildAsync(
        CreateGuildRequest body,
        ISender sender,
        SessionSigner signer,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        try
        {
            var guild = await sender.Send(
                new CreateGuildCommand(CurrentHero.Require(http, signer), body.ServerId, body.Name, body.ParentGuildId),
                cancellationToken);
            return Results.Ok(new { guild.Id, guild.Name, guild.ServerId });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Results.Json(new { error = ex.Message }, statusCode: 401);
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { error = ex.Message });
        }
    }

    private static async Task<IResult> CreatePartyAsync(
        CreatePartyRequest body,
        ISender sender,
        SessionSigner signer,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        try
        {
            var party = await sender.Send(new CreatePartyCommand(CurrentHero.Require(http, signer), body.GuildId, body.Name), cancellationToken);
            return Results.Ok(new { party.Id, party.Name, party.GuildId, party.SharedXp });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Results.Json(new { error = ex.Message }, statusCode: 401);
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { error = ex.Message });
        }
    }

    private static async Task<IResult> PartyAsync(
        Guid partyId,
        ISender sender,
        SessionSigner signer,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        try
        {
            var sheet = await sender.Send(new GetPartySheetQuery(CurrentHero.Require(http, signer), partyId), cancellationToken);
            if (sheet is null)
            {
                return Results.NotFound();
            }

            return Results.Ok(new
            {
                party = new { sheet.Party.Id, sheet.Party.Name, sheet.SharedXp },
                guild = new { sheet.Guild.Id, sheet.Guild.Name },
                server = new { sheet.Server.Id, sheet.Server.Name, sheet.IndividualLeaderboardEnabled },
                members = sheet.Members.Select(m => new
                {
                    m.HeroId,
                    m.DisplayName,
                    m.JobName,
                    m.IsLeader,
                    totalXp = sheet.IndividualLeaderboardEnabled ? m.TotalXp : (double?)null
                })
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Results.Json(new { error = ex.Message }, statusCode: 401);
        }
        catch (ArgumentException ex)
        {
            return Results.Json(new { error = ex.Message }, statusCode: 403);
        }
    }

    private static async Task<IResult> AssignAsync(
        AssignRequest body,
        ISender sender,
        SessionSigner signer,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        try
        {
            var membership = await sender.Send(new AssignMembershipCommand(
                CurrentHero.Require(http, signer),
                body.TargetHeroId,
                body.ServerId,
                body.GuildId,
                body.PartyId,
                body.IsPartyLeader,
                body.IsGuildLeader,
                body.IsModerator), cancellationToken);
            return Results.Ok(new { membership.HeroId, membership.GuildId, membership.PartyId, membership.IsPartyLeader, membership.IsGuildLeader, membership.IsModerator });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Results.Json(new { error = ex.Message }, statusCode: 401);
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { error = ex.Message });
        }
    }

    private static async Task<IResult> CreateQuestTypeAsync(
        QuestTypeRequest body,
        ISender sender,
        SessionSigner signer,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        try
        {
            _ = CurrentHero.Require(http, signer);
            if (!Enum.TryParse<QuestKind>(body.Kind, true, out var kind))
            {
                return Results.BadRequest(new { error = "kind deve ser mob, boss ou sidequest." });
            }

            var type = await sender.Send(new CreateQuestTypeCommand(
                body.Slug,
                body.Name,
                kind,
                body.BaseXp,
                new HeroAttributes(
                    body.Charisma,
                    body.Strength,
                    body.Agility,
                    body.Intelligence,
                    body.Stamina)), cancellationToken);
            return Results.Ok(RpgMapper.QuestType(type));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Results.Json(new { error = ex.Message }, statusCode: 401);
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { error = ex.Message });
        }
    }
}

public sealed record ChangeJobRequest(string JobSlug);
public sealed record InventoryRequest(string Name, string? Kind, DateOnly? EarnedOn, string? Issuer);
public sealed record HoursXpRequest(DateOnly Start, DateOnly End, double Hours, double? XpPerHour);
public sealed record NameRequest(string Name);
public sealed record JoinRequest(string InviteCode, Guid? GuildId, Guid? PartyId);
public sealed record CreateGuildRequest(Guid ServerId, string Name, Guid? ParentGuildId);
public sealed record CreatePartyRequest(Guid GuildId, string Name);
public sealed record AssignRequest(Guid TargetHeroId, Guid ServerId, Guid? GuildId, Guid? PartyId, bool IsPartyLeader, bool IsGuildLeader, bool IsModerator = false);
public sealed record QuestTypeRequest(
    string Slug,
    string Name,
    string Kind,
    double BaseXp,
    int Charisma = 0,
    int Strength = 0,
    int Agility = 0,
    int Intelligence = 0,
    int Stamina = 0);
