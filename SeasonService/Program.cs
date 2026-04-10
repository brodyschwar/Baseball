using Microsoft.EntityFrameworkCore;
using SeasonService.Application;
using SeasonService.Infrastructure;
using SeasonService.Infrastructure.Persistence;
using SeasonService.Presentation;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplication();
builder.Services.AddPresentation();
builder.Services.AddOpenApi();

var app = builder.Build();

// Apply EF migrations on startup.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<SeasonDbContext>();
    await db.Database.MigrateAsync();
}

app.MapPresentation();
app.MapOpenApi();

app.Run();
