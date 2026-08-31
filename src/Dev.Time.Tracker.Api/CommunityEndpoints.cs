using Dev.Time.Tracker.Application.Common;
using Dev.Time.Tracker.Application.Community;
using Dev.Time.Tracker.Domain.Community;
using Dev.Time.Tracker.Infrastructure.Auth;

using MediatR;

namespace Dev.Time.Tracker.Api;

public static class CommunityEndpoints
{
    public static WebApplication MapCommunityEndpoints(this WebApplication app)
    {
        app.MapGet("/api/dashboard", DashboardAsync);
        app.MapPost("/api/gathering-types", CreateTypeAsync);
        app.MapPost("/api/gatherings", CreateGatheringAsync);
        app.MapPost("/api/gatherings/{id:guid}/join", JoinAsync);
        app.MapPost("/api/gatherings/{id:guid}/rate", RateAsync);
        app.MapPost("/api/gatherings/{id:guid}/settle", SettleAsync);
        app.MapPost("/api/gathering-challenges/{id:guid}/answers", AnswerAsync);
        app.MapPost("/api/forum/threads", CreateThreadAsync);
        app.MapGet("/api/forum/threads/{id:guid}", GetThreadAsync);
        app.MapPost("/api/forum/threads/{id:guid}/posts", ReplyAsync);
        app.MapPost("/api/forum/threads/{id:guid}/solve", SolveAsync);
        app.MapPost("/api/social", SocialAsync);
        app.MapPost("/api/certificates/{id:guid}/review", ReviewCertAsync);
        return app;
    }

    private static async Task<IResult> DashboardAsync(ISender sender, SessionSigner signer, HttpContext http, CancellationToken cancellationToken)
    {
        try
        {
            var dash = await sender.Send(new GetDashboardQuery(CurrentHero.Require(http, signer)), cancellationToken);
            return Results.Ok(MapDashboard(dash));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Results.Json(new { error = ex.Message }, statusCode: 401);
        }
        catch (ForbiddenException ex)
        {
            return Results.Json(new { error = ex.Message }, statusCode: 403);
        }
    }

    private static async Task<IResult> CreateTypeAsync(GatheringTypeRequest body, ISender sender, SessionSigner signer, HttpContext http, CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<GatheringKind>(body.Kind, true, out var kind))
        {
            return Results.BadRequest(new { error = "kind deve ser mandatory ou optional." });
        }

        return await SendAsync(http, signer, () => sender.Send(
            new CreateGatheringTypeCommand(CurrentHero.Require(http, signer), body.Slug, body.Name, kind, body.AttendanceXp, body.OrganizerXp),
            cancellationToken));
    }

    private static async Task<IResult> CreateGatheringAsync(CreateGatheringRequest body, ISender sender, SessionSigner signer, HttpContext http, CancellationToken cancellationToken)
    {
        return await SendAsync(http, signer, () => sender.Send(
            new CreateGatheringCommand(
                CurrentHero.Require(http, signer),
                body.TypeId,
                body.Title,
                body.Description,
                body.StartsAt,
                body.Challenges,
                body.ExtraXp),
            cancellationToken));
    }

    private static async Task<IResult> JoinAsync(Guid id, ISender sender, SessionSigner signer, HttpContext http, CancellationToken cancellationToken) =>
        await SendAsync(http, signer, () => sender.Send(new JoinGatheringCommand(CurrentHero.Require(http, signer), id), cancellationToken));

    private static async Task<IResult> RateAsync(Guid id, RateRequest body, ISender sender, SessionSigner signer, HttpContext http, CancellationToken cancellationToken) =>
        await SendAsync(http, signer, () => sender.Send(new RateGatheringCommand(CurrentHero.Require(http, signer), id, body.Rating), cancellationToken));

    private static async Task<IResult> SettleAsync(Guid id, ISender sender, SessionSigner signer, HttpContext http, CancellationToken cancellationToken) =>
        await SendAsync(http, signer, () => sender.Send(new SettleGatheringCommand(CurrentHero.Require(http, signer), id), cancellationToken));

    private static async Task<IResult> AnswerAsync(Guid id, AnswerRequest body, ISender sender, SessionSigner signer, HttpContext http, CancellationToken cancellationToken) =>
        await SendAsync(http, signer, () => sender.Send(new AnswerGatheringChallengeCommand(CurrentHero.Require(http, signer), id, body.Body), cancellationToken));

    private static async Task<IResult> CreateThreadAsync(ThreadRequest body, ISender sender, SessionSigner signer, HttpContext http, CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<ForumThreadKind>(body.Kind, true, out var kind))
        {
            return Results.BadRequest(new { error = "kind deve ser quest, faq ou challenge." });
        }

        return await SendAsync(http, signer, () => sender.Send(
            new CreateForumThreadCommand(CurrentHero.Require(http, signer), kind, body.Title, body.Body, body.RelatedQuestId),
            cancellationToken));
    }

    private static async Task<IResult> GetThreadAsync(Guid id, ISender sender, SessionSigner signer, HttpContext http, CancellationToken cancellationToken)
    {
        try
        {
            var detail = await sender.Send(new GetForumThreadQuery(CurrentHero.Require(http, signer), id), cancellationToken);
            return detail is null ? Results.NotFound() : Results.Ok(new
            {
                thread = new { detail.Thread.Id, kind = detail.Thread.Kind.ToString(), detail.Thread.Title, detail.Thread.Body, status = detail.Thread.Status.ToString(), detail.Thread.CreatedByHeroId, detail.Thread.SolvedByHeroId },
                posts = detail.Posts.Select(p => new { p.Id, p.HeroId, p.Body, p.CreatedAt })
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Results.Json(new { error = ex.Message }, statusCode: 401);
        }
        catch (ForbiddenException ex)
        {
            return Results.Json(new { error = ex.Message }, statusCode: 403);
        }
    }

    private static async Task<IResult> ReplyAsync(Guid id, AnswerRequest body, ISender sender, SessionSigner signer, HttpContext http, CancellationToken cancellationToken) =>
        await SendAsync(http, signer, () => sender.Send(new ReplyForumCommand(CurrentHero.Require(http, signer), id, body.Body), cancellationToken));

    private static async Task<IResult> SolveAsync(Guid id, ISender sender, SessionSigner signer, HttpContext http, CancellationToken cancellationToken) =>
        await SendAsync(http, signer, () => sender.Send(new SolveForumCommand(CurrentHero.Require(http, signer), id), cancellationToken));

    private static async Task<IResult> SocialAsync(SocialRequest body, ISender sender, SessionSigner signer, HttpContext http, CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<SocialKind>(body.Kind, true, out var kind))
        {
            return Results.BadRequest(new { error = "kind deve ser tip, feedback, gift ou opinion." });
        }

        return await SendAsync(http, signer, () => sender.Send(
            new SendSocialCommand(CurrentHero.Require(http, signer), body.ToHeroId, kind, body.Message),
            cancellationToken));
    }

    private static async Task<IResult> ReviewCertAsync(Guid id, ReviewRequest body, ISender sender, SessionSigner signer, HttpContext http, CancellationToken cancellationToken) =>
        await SendAsync(http, signer, () => sender.Send(new ReviewCertificateCommand(CurrentHero.Require(http, signer), id, body.Approve), cancellationToken));

    private static object MapDashboard(DashboardSnapshot dash) => new
    {
        dash.ServerId,
        dash.ServerName,
        dash.CanLead,
        dash.CanModerate,
        todos = dash.Todos.Select(t => new { t.Kind, t.Title, t.Href, t.Detail }),
        openQuests = dash.OpenQuests.Select(q => new { q.Id, q.Label, q.Status, q.Source, q.Shared }),
        roster = dash.Roster.Select(h => new { h.Id, h.DisplayName, h.JobName, h.IsModerator }),
        gatherings = dash.Gatherings.Select(g => new { g.Id, g.Title, g.TypeName, g.Kind, g.Status, g.StartsAt, g.Enrolled, challenges = g.Challenges.Select(c => new { c.Id, c.Prompt, c.ExtraXp }) }),
        gatheringTypes = dash.GatheringTypes.Select(t => new { t.Id, t.Slug, t.Name, kind = t.Kind.ToString(), t.AttendanceXp, t.OrganizerXp }),
        threads = dash.Threads.Select(t => new { t.Id, t.Kind, t.Title, t.Status, t.Posts, t.CreatedByHeroId }),
        certificates = dash.Certificates.Select(c => new { c.Id, c.HeroId, c.HeroName, c.Name, c.Kind, c.ReviewStatus }),
        social = dash.Social.Select(s => new { s.Id, s.From, s.To, s.Kind, s.Message, s.CreatedAt })
    };

    private static async Task<IResult> SendAsync<T>(HttpContext http, SessionSigner signer, Func<Task<T>> send)
    {
        try
        {
            _ = CurrentHero.Require(http, signer);
            return Results.Ok(await send());
        }
        catch (UnauthorizedAccessException ex)
        {
            return Results.Json(new { error = ex.Message }, statusCode: 401);
        }
        catch (ForbiddenException ex)
        {
            return Results.Json(new { error = ex.Message }, statusCode: 403);
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { error = ex.Message });
        }
    }
}

public sealed record GatheringTypeRequest(string Slug, string Name, string Kind, double AttendanceXp, double OrganizerXp);
public sealed record CreateGatheringRequest(Guid TypeId, string Title, string? Description, DateTimeOffset StartsAt, IReadOnlyList<string>? Challenges, double ExtraXp = 15);
public sealed record RateRequest(int Rating);
public sealed record AnswerRequest(string Body);
public sealed record ThreadRequest(string Kind, string Title, string Body, Guid? RelatedQuestId);
public sealed record SocialRequest(Guid ToHeroId, string Kind, string Message);
public sealed record ReviewRequest(bool Approve);