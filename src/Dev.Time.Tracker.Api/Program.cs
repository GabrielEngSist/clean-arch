using Dev.Time.Tracker.Api;
using Dev.Time.Tracker.Application;
using Dev.Time.Tracker.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure();
builder.Services.AddOpenApi();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        var origins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>()
                      ?? ["http://localhost:5173", "http://127.0.0.1:5173"];
        policy.SetIsOriginAllowed(origin =>
            {
                if (origins.Contains(origin, StringComparer.OrdinalIgnoreCase))
                {
                    return true;
                }

                if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri))
                {
                    return false;
                }

                return uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
                       || uri.Host is "127.0.0.1" or "::1"
                       || uri.Host.EndsWith(".local", StringComparison.OrdinalIgnoreCase)
                       || System.Net.IPAddress.TryParse(uri.Host, out _);
            })
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

app.UseCors();
app.MapOpenApi();
app.MapCalculationEndpoints();
app.MapRankingEndpoints();
app.MapShareEndpoints();

await app.RunAsync();
