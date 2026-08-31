using Dev.Time.Tracker.Api;
using Dev.Time.Tracker.Application;
using Dev.Time.Tracker.Infrastructure;

LoadDotEnvFromAncestors();

var builder = WebApplication.CreateBuilder(args);
var databaseUrl = Environment.GetEnvironmentVariable("DATABASE_URL");
if (!string.IsNullOrWhiteSpace(databaseUrl))
{
    builder.Configuration["DATABASE_URL"] = databaseUrl;
}

var unpooled = Environment.GetEnvironmentVariable("DATABASE_URL_UNPOOLED");
if (!string.IsNullOrWhiteSpace(unpooled))
{
    builder.Configuration["DATABASE_URL_UNPOOLED"] = unpooled;
}

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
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
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

var app = builder.Build();

var dataDir = Path.Combine(app.Environment.ContentRootPath, "App_Data");
Directory.CreateDirectory(dataDir);

app.UseCors();

app.MapOpenApi();
app.MapCalculationEndpoints();
app.MapRankingEndpoints();
app.MapShareEndpoints();
app.MapAuthEndpoints();
app.MapRpgEndpoints();
app.MapIntegrationEndpoints();
app.MapCommunityEndpoints();
app.MapEventEndpoints();

await app.RunAsync();

static void LoadDotEnv(string path)
{
    var full = Path.GetFullPath(path);
    if (!File.Exists(full))
    {
        return;
    }

    foreach (var raw in File.ReadAllLines(full))
    {
        var line = raw.Trim();
        if (line.Length == 0 || line.StartsWith('#'))
        {
            continue;
        }

        var separator = line.IndexOf('=');
        if (separator <= 0)
        {
            continue;
        }

        var key = line[..separator].Trim();
        var value = line[(separator + 1)..].Trim().Trim('"');
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(key)))
        {
            Environment.SetEnvironmentVariable(key, value);
        }
    }
}

static void LoadDotEnvFromAncestors()
{
    var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
    for (var i = 0; i < 8 && dir is not null; i++, dir = dir.Parent)
    {
        LoadDotEnv(Path.Combine(dir.FullName, ".env"));
    }
}
