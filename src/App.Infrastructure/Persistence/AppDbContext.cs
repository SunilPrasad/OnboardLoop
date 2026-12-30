using App.Domain.Common;
using App.Infrastructure.Documents;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace App.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options, CurrentTenant currentTenant) : DbContext(options)
{
    public DbSet<Tenant> Tenants => Set<Tenant>();

    public DbSet<SourceDocument> SourceDocuments => Set<SourceDocument>();

    public DbSet<StoredChunk> Chunks => Set<StoredChunk>();

    internal TenantId? CurrentTenantId => currentTenant.Id;

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.Properties<TenantId>().HaveConversion<TenantIdConverter>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // pgvector stores the embeddings that RAG searches.
        modelBuilder.HasPostgresExtension("vector");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // The first of two tenant checks. The second is row-level security in PostgreSQL.
        modelBuilder.Entity<Tenant>().HasQueryFilter(tenant => tenant.Id == CurrentTenantId);
        modelBuilder.Entity<SourceDocument>().HasQueryFilter(document => document.TenantId == CurrentTenantId);
        modelBuilder.Entity<StoredChunk>().HasQueryFilter(chunk => chunk.TenantId == CurrentTenantId);
    }

    private sealed class TenantIdConverter() : ValueConverter<TenantId, Guid>(id => id.Value, value => new TenantId(value));
}
