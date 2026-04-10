using LeagueService.Application;
using LeagueService.Infrastructure;
using LeagueService.Infrastructure.Persistence;
using LeagueService.Presentation;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplication();
builder.Services.AddPresentation();
builder.Services.AddOpenApi();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<LeagueDbContext>();
    await db.Database.MigrateAsync();
}

app.MapPresentation();
app.MapOpenApi();

app.Run();
