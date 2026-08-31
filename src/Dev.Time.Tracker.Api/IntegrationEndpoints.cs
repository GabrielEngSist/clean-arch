using Dev.Time.Tracker.Application.Common;
using Dev.Time.Tracker.Application.Integrations;
using Dev.Time.Tracker.Infrastructure.Auth;
using MediatR;

namespace Dev.Time.Tracker.Api;

public static class IntegrationEndpoints
{
    public static WebApplication MapIntegrationEndpoints(this WebApplication app)
    {
        app.MapGet("/api/integrations", ListAsync);
        app.MapPost("/api/integrations", CreateAsync);
        app.MapDelete("/api/integrations/{id:guid}", RevokeAsync);
        return app;
    }

    private static async Task<IResult> ListAsync(
        Guid serverId,
        ISender sender,
        SessionSigner signer,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        try
        {
            var items = await sender.Send(
                new ListIntegrationsQuery(CurrentHero.Require(http, signer), serverId),
                cancellationToken);
            var baseUrl = $"{http.Request.Scheme}://{http.Request.Host}";
            return Results.Ok(items.Select(item => Map(item, baseUrl, includeKey: false)));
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

    private static async Task<IResult> CreateAsync(
        CreateIntegrationRequest body,
        ISender sender,
        SessionSigner signer,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        try
        {
            var created = await sender.Send(
                new CreateIntegrationCommand(
                    CurrentHero.Require(http, signer),
                    body.ServerId,
                    body.Name,
                    body.SourceSlug,
                    body.GuildId,
                    body.PartyId),
                cancellationToken);
            var baseUrl = $"{http.Request.Scheme}://{http.Request.Host}";
            return Results.Ok(Map(created.Integration, baseUrl, includeKey: true, created.ApiKey));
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

    private static async Task<IResult> RevokeAsync(
        Guid id,
        ISender sender,
        SessionSigner signer,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        try
        {
            await sender.Send(new RevokeIntegrationCommand(CurrentHero.Require(http, signer), id), cancellationToken);
            return Results.NoContent();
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

    private static object Map(Domain.World.Integration item, string baseUrl, bool includeKey, string? apiKey = null) => new
    {
        item.Id,
        item.Name,
        item.SourceSlug,
        item.ServerId,
        item.GuildId,
        item.PartyId,
        item.KeyPrefix,
        item.CreatedAt,
        item.RevokedAt,
        webhookUrl = $"{baseUrl}/webhooks/{item.Id}",
        apiKey = includeKey ? apiKey : null
    };
}

public sealed record CreateIntegrationRequest(
    string Name,
    string SourceSlug,
    Guid ServerId,
    Guid? GuildId,
    Guid? PartyId);
