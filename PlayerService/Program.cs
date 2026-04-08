using PlayerService.Application;
using PlayerService.Infrastructure;
using PlayerService.Presentation;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplication();
builder.Services.AddPresentation();

var app = builder.Build();

app.MapPresentation();

app.Run();
