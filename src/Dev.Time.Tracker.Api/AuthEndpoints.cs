using System.Security.Claims;

using Dev.Time.Tracker.Application.Rpg;
using Dev.Time.Tracker.Infrastructure.Auth;

using MediatR;

namespace Dev.Time.Tracker.Api;

public static class AuthEndpoints
{
    public static WebApplication MapAuthEndpoints(this WebApplication app)
    {
        app.MapPost("/api/auth/dev-login", DevLoginAsync);
        app.MapPost("/api/auth/oidc", OidcAsync);
        app.MapPost("/api/auth/logout", Logout);
        app.MapGet("/api/auth/me", MeAsync);
        return app;
    }

    private static async Task<IResult> DevLoginAsync(
        DevLoginRequest body,
        ISender sender,
        SessionSigner signer,
        HttpContext http,
        IConfiguration config,
        CancellationToken cancellationToken)
    {
        var allowed = config.GetValue("Auth:AllowDevLogin", true);
        if (!allowed)
        {
            return Results.Forbid();
        }

        if (string.IsNullOrWhiteSpace(body.Email) && string.IsNullOrWhiteSpace(body.DisplayName))
        {
            return Results.BadRequest(new { error = "Informe email ou nome." });
        }

        var email = body.Email?.Trim().ToLowerInvariant();
        var subject = "dev:" + (email ?? body.DisplayName!.Trim().ToLowerInvariant());
        try
        {
            var hero = await sender.Send(new EnsureHeroCommand(
                subject,
                body.DisplayName ?? email ?? "Herói",
                email,
                body.Handle,
                body.JobSlug,
                body.ArchetypeSlug), cancellationToken);
            CurrentHero.WriteCookie(http.Response, signer.Issue(hero.Id, TimeSpan.FromDays(14)), http.Request.IsHttps);
            return Results.Ok(new { hero.Id, hero.DisplayName, hero.Email });
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return Results.BadRequest(new { error = ex.Message });
        }
    }

    private static async Task<IResult> OidcAsync(
        HttpContext http,
        ISender sender,
        SessionSigner signer,
        IConfiguration config,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(config["Auth:Authority"]))
        {
            return Results.BadRequest(new { error = "Auth:Authority não está configurada. No MVP use POST /api/auth/dev-login. Com Authority, adicione JwtBearer no host." });
        }

        if (http.User.Identity?.IsAuthenticated != true)
        {
            return Results.Unauthorized();
        }

        var subject = http.User.FindFirstValue("sub") ?? http.User.FindFirstValue(ClaimTypes.NameIdentifier);
        var email = http.User.FindFirstValue("email") ?? http.User.FindFirstValue(ClaimTypes.Email);
        var name = http.User.FindFirstValue("name") ?? http.User.FindFirstValue(ClaimTypes.Name) ?? email ?? "Herói";
        if (string.IsNullOrWhiteSpace(subject))
        {
            return Results.Unauthorized();
        }

        var hero = await sender.Send(new EnsureHeroCommand(subject, name, email, null, null, null), cancellationToken);
        CurrentHero.WriteCookie(http.Response, signer.Issue(hero.Id, TimeSpan.FromDays(14)), http.Request.IsHttps);
        return Results.Ok(new { hero.Id, hero.DisplayName, hero.Email });
    }

    private static IResult Logout(HttpContext http)
    {
        http.Response.Cookies.Delete(CurrentHero.CookieName);
        return Results.Ok(new { ok = true });
    }

    private static async Task<IResult> MeAsync(ISender sender, SessionSigner signer, HttpContext http, CancellationToken cancellationToken)
    {
        var id = CurrentHero.ReadId(http, signer);
        if (id is null)
        {
            return Results.Unauthorized();
        }

        var sheet = await sender.Send(new GetHeroSheetQuery(id.Value), cancellationToken);
        return sheet is null ? Results.Unauthorized() : Results.Ok(RpgMapper.Sheet(sheet));
    }
}

public sealed record DevLoginRequest(
    string? Email,
    string? DisplayName,
    string? Handle,
    string? JobSlug,
    string? ArchetypeSlug);