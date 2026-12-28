using App.Infrastructure;

// Slow work runs here, away from web requests: reading documents, creating embeddings, writing lessons.
// Each job is added as a hosted service together with the feature that needs it.
var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);

await builder.Build().RunAsync();
