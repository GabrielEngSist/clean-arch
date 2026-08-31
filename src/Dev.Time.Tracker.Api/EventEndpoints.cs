using System.Text;

using Dev.Time.Tracker.Application.Common;
using Dev.Time.Tracker.Application.Ingestion;
using Dev.Time.Tracker.Application.Rpg;
using Dev.Time.Tracker.Domain.World;
using Dev.Time.Tracker.Infrastructure.Auth;

using MediatR;

namespace Dev.Time.Tracker.Api;

public static class EventEndpoints
{
    public static WebApplication MapEventEndpoints(this WebApplication app)
    {
        app.MapPost("/api/events", IngestAuthenticatedAsync);
        app.MapPost("/webhooks/{integrationId:guid}", WebhookAsync);
        return app;
    }

    private static async Task<IResult> IngestAuthenticatedAsync(
        InboundEventV1 body,
        ISender sender,
        SessionSigner signer,
        IWebhookAuthenticator authenticator,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        try
        {
            var authorization = http.Request.Headers.Authorization.ToString();
            Integration? integration = null;
            Guid? sessionHeroId = null;
            if (!string.IsNullOrWhiteSpace(authorization))
            {
                integration = await authenticator.AuthenticateBearerAsync(authorization, cancellationToken);
                if (integration is null)
                {
                    return Results.Unauthorized();
                }
            }
            else
            {
                sessionHeroId = CurrentHero.Require(http, signer);
            }

            var result = await sender.Send(new IngestEventCommand(body, sessionHeroId, integration), cancellationToken);
            return Results.Ok(result);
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

    private static async Task<IResult> WebhookAsync(
        Guid integrationId,
        HttpContext http,
        IInboundEventParser parser,
        IWebhookAuthenticator authenticator,
        IIssueTrackerPort issues,
        IGitHostPort git,
        IQualityGatePort quality,
        ISender sender,
        CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(http.Request.Body, Encoding.UTF8);
        var raw = await reader.ReadToEndAsync(cancellationToken);
        var signature = http.Request.Headers["X-Webhook-Signature"].ToString();
        if (string.IsNullOrEmpty(signature))
        {
            signature = http.Request.Headers["X-Hub-Signature-256"].ToString();
        }

        var authorization = http.Request.Headers.Authorization.ToString();
        var integration = await authenticator.AuthenticateAsync(
            integrationId,
            authorization,
            string.IsNullOrEmpty(signature) ? null : signature,
            raw,
            cancellationToken);
        if (integration is null)
        {
            return Results.Unauthorized();
        }

        InboundEventV1? inbound = null;
        var source = integration.SourceSlug;
        var mapped = await issues.TryMapAsync(source, raw, cancellationToken)
                     ?? await git.TryMapAsync(source, raw, cancellationToken)
                     ?? await quality.TryMapAsync(source, raw, cancellationToken);
        if (mapped is not null)
        {
            inbound = mapped;
        }
        else if (!parser.TryParseEvent(raw, out inbound, out var error) || inbound is null)
        {
            return Results.BadRequest(new { error = error ?? "Evento inválido." });
        }

        inbound = inbound with { Source = source };
        try
        {
            var result = await sender.Send(new IngestEventCommand(inbound, null, integration), cancellationToken);
            return Results.Ok(result);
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