using Microsoft.EntityFrameworkCore;
using TeamService.Application;
using TeamService.Infrastructure;
using TeamService.Infrastructure.Persistence;
using TeamService.Presentation;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplication();
builder.Services.AddPresentation();
builder.Services.AddOpenApi();

var app = builder.Build();

// Apply EF migrations on startup. Cheap for a reference service with a single
// database, and means `docker compose up` is enough to get a working stack
// without a separate migration step.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TeamDbContext>();
    await db.Database.MigrateAsync();
}

app.MapPresentation();
app.MapOpenApi();

app.Run();
