using App.Api.Features.Status.GetStatus;
using App.Api.Platform.Health;
using App.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddAppHealthChecks();
builder.Services.AddScoped<GetStatusHandler>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapAppHealthChecks();

var api = app.MapGroup("/api");
api.MapGetStatus();

await app.RunAsync();
