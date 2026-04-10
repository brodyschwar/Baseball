using ImportService.Application;
using ImportService.Infrastructure;
using ImportService.Infrastructure.Persistence;
using ImportService.Presentation;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddPresentation();

var app = builder.Build();

// Apply EF migrations on startup.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ImportDbContext>();
    await db.Database.MigrateAsync();
}

app.MapPresentation();

app.Run();
