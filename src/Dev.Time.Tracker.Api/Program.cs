using Dev.Time.Tracker.Api;
using Dev.Time.Tracker.Application;
using Dev.Time.Tracker.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure();
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();
app.MapOpenApi();
app.MapCalculoEndpoints();
app.MapRankingEndpoints();

app.Run();
