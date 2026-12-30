using App.Domain.Common;
using App.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace App.Infrastructure.Documents;

public sealed class SourceDocument
{
    public required TenantId TenantId { get; init; }

    public required Guid Id { get; init; }

    public required string Name { get; init; }

    /// <summary>The model that made the embeddings. Embeddings from different models cannot be compared.</summary>
    public required string EmbeddingModel { get; init; }

    public DateTimeOffset CreatedAt { get; private set; }
}

internal sealed class SourceDocumentConfiguration : IEntityTypeConfiguration<SourceDocument>
{
    public void Configure(EntityTypeBuilder<SourceDocument> builder)
    {
        builder.ToTable("source_documents");
        builder.HasKey(document => new { document.TenantId, document.Id });
        builder.HasIndex(document => new { document.TenantId, document.Name }).IsUnique();
        builder.HasOne<Tenant>().WithMany().HasForeignKey(document => document.TenantId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(document => document.CreatedAt).HasDefaultValueSql("now()");
    }
}
