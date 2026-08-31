using System.Text.Json;

using Dev.Time.Tracker.Application.Common.Interfaces;

namespace Dev.Time.Tracker.Api;

public static class ShareEndpoints
{
    public static WebApplication MapShareEndpoints(this WebApplication app)
    {
        app.MapPost("/api/shares", CreateAsync)
            .WithName("CreateShare")
            .WithSummary("Stores calculator parameters and returns a short share id.");

        app.MapGet("/api/shares/{id}", GetAsync)
            .WithName("GetShare")
            .WithSummary("Returns the calculator parameters stored for a short share id.");

        return app;
    }

    private static async Task<IResult> CreateAsync(
        JsonElement body,
        IShareStore store,
        CancellationToken cancellationToken)
    {
        var id = await store.CreateAsync(body.GetRawText(), cancellationToken);
        return Results.Created($"/api/shares/{id}", new { id, path = $"/s/{id}" });
    }

    private static async Task<IResult> GetAsync(
        string id,
        IShareStore store,
        CancellationToken cancellationToken)
    {
        var json = await store.GetAsync(id, cancellationToken);
        if (json is null)
        {
            return Results.NotFound(new { error = "Share not found." });
        }

        return Results.Content(json, "application/json");
    }
}