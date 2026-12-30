using App.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pgvector;

namespace App.Infrastructure.Documents;

/// <summary>A chunk as it is saved: the text for the AI to read, and the embedding to find it by.</summary>
public sealed class StoredChunk
{
    /// <summary>How many numbers text-embedding-3-small gives. Another size needs a migration.</summary>
    public const int EmbeddingSize = 1536;

    public required TenantId TenantId { get; init; }

    public required Guid Id { get; init; }

    public required Guid DocumentId { get; init; }

    public SourceDocument? Document { get; private set; }

    /// <summary>The place of the chunk in the document, starting at 1.</summary>
    public required int Position { get; init; }

    public required string[] Headings { get; init; }

    public required string Text { get; init; }

    public required int FirstPage { get; init; }

    public required int LastPage { get; init; }

    public required Vector Embedding { get; init; }
}

internal sealed class StoredChunkConfiguration : IEntityTypeConfiguration<StoredChunk>
{
    public void Configure(EntityTypeBuilder<StoredChunk> builder)
    {
        builder.ToTable("chunks");
        builder.HasKey(chunk => new { chunk.TenantId, chunk.Id });
        builder.HasIndex(chunk => new { chunk.TenantId, chunk.DocumentId, chunk.Position }).IsUnique();
        builder.HasOne(chunk => chunk.Document).WithMany()
            .HasForeignKey(chunk => new { chunk.TenantId, chunk.DocumentId })
            .OnDelete(DeleteBehavior.Restrict);

        // No vector index yet: comparing every chunk is exact, and fast enough until there are many more.
        builder.Property(chunk => chunk.Embedding).HasColumnType($"vector({StoredChunk.EmbeddingSize})");
    }
}
