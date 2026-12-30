using App.Infrastructure.Documents;
using App.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace App.Infrastructure;

/// <summary>Registers everything the API and the worker share.</summary>
public static class InfrastructureServices
{
    public const string DatabaseConnectionName = "Database";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
        {
            // Read when first used, so tests and containers can supply the value late.
            var connectionString = configuration.GetConnectionString(DatabaseConnectionName)
                ?? throw new InvalidOperationException(
                    $"Set the connection string 'ConnectionStrings__{DatabaseConnectionName}'.");

            options.UseAppDatabase(connectionString);
        });

        services.AddScoped<CurrentTenant>();
        services.AddScoped<DocumentStore>();

        return services;
    }

    internal static DbContextOptionsBuilder UseAppDatabase(
        this DbContextOptionsBuilder options, string connectionString) =>
        options
            .UseNpgsql(connectionString, npgsql => npgsql.UseVector())
            .UseSnakeCaseNamingConvention()
            .AddInterceptors(new TenantConnectionInterceptor());
}
