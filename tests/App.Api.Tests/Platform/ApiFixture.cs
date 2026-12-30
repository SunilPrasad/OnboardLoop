using App.Domain.Common;
using App.Infrastructure.Persistence;
using DotNet.Testcontainers.Builders;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Testcontainers.PostgreSql;

namespace App.Api.Tests.Platform;

/// <summary>
/// Runs the API against a real PostgreSQL with pgvector, the same image used in deployment. The owner
/// creates the tables and the API connects as the restricted app_user, as it does on the server.
/// </summary>
public sealed class ApiFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string AppUserPassword = "test";

    private readonly PostgreSqlContainer _database =
        new PostgreSqlBuilder("pgvector/pgvector:1.0.0-pg18-bookworm")
            .WithEnvironment("APP_DB_PASSWORD", AppUserPassword)
            .WithResourceMapping(
                FilePath.Of(Path.Combine(AppContext.BaseDirectory, "create-app-user.sh")),
                DirectoryPath.Of("/docker-entrypoint-initdb.d/"))
            .Build();

    public async Task InitializeAsync()
    {
        await _database.StartAsync();

        await using var ownerApi = WithWebHostBuilder(builder =>
            builder.UseSetting("ConnectionStrings:Database", _database.GetConnectionString()));
        await using var scope = ownerApi.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await DisposeAsync();
        await _database.DisposeAsync();
    }

    /// <summary>Starts work for one company, creating the company first when it is new.</summary>
    public async Task<AsyncServiceScope> CreateTenantScopeAsync(TenantId tenantId)
    {
        var scope = Services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<CurrentTenant>().Set(tenantId);
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (!await db.Tenants.AnyAsync())
        {
            db.Tenants.Add(new Tenant { Id = tenantId, Name = $"Company {tenantId}" });
            await db.SaveChangesAsync();
        }

        return scope;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("ConnectionStrings:Database", new NpgsqlConnectionStringBuilder(_database.GetConnectionString())
        {
            Username = "app_user",
            Password = AppUserPassword,
        }.ConnectionString);
}
