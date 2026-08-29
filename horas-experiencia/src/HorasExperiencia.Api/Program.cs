using HorasExperiencia.Api;
using HorasExperiencia.Application;
using HorasExperiencia.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure();
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();
app.MapOpenApi();
app.MapCalculoEndpoints();

app.Run();
