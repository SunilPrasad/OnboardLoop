using App.Domain.Documents;
using App.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Pgvector;
using Pgvector.EntityFrameworkCore;

namespace App.Infrastructure.Documents;

/// <summary>Saves the current company's chunks with their embeddings, and searches them (REQ-DOC-003).</summary>
public sealed class DocumentStore(AppDbContext db, CurrentTenant tenant)
{
    public Task<bool> IsSavedAsync(string name, CancellationToken cancellationToken) =>
        db.SourceDocuments.AnyAsync(document => document.Name == name, cancellationToken);

    /// <summary>Saves the document and all its chunks, or nothing at all.</summary>
    public async Task SaveAsync(
        string name, string embeddingModel, IReadOnlyList<EmbeddedChunk> chunks, CancellationToken cancellationToken)
    {
        var tenantId = tenant.Require();
        var document = new SourceDocument
        {
            TenantId = tenantId,
            Id = Guid.CreateVersion7(),
            Name = name,
            EmbeddingModel = embeddingModel,
        };

        db.SourceDocuments.Add(document);
        db.Chunks.AddRange(chunks.Select((item, index) => new StoredChunk
        {
            TenantId = tenantId,
            Id = Guid.CreateVersion7(),
            DocumentId = document.Id,
            Position = index + 1,
            Headings = [.. item.Chunk.Headings],
            Text = item.Chunk.Text,
            FirstPage = item.Chunk.FirstPage,
            LastPage = item.Chunk.LastPage,
            Embedding = new Vector(item.Embedding),
        }));
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ChunkMatch>> SearchAsync(
        ReadOnlyMemory<float> question, string embeddingModel, int count, CancellationToken cancellationToken)
    {
        var embedding = new Vector(question);
        var found = await db.Chunks
            .TagWith("Chunks.Search")
            .AsNoTracking()
            .Where(chunk => chunk.Document!.EmbeddingModel == embeddingModel)
            .Select(chunk => new
            {
                chunk.Headings,
                chunk.Text,
                chunk.FirstPage,
                chunk.LastPage,
                Distance = chunk.Embedding.CosineDistance(embedding),
            })
            .OrderBy(chunk => chunk.Distance)
            .Take(count)
            .ToListAsync(cancellationToken);

        // pgvector gives a distance, where smaller is closer. The score is the opposite.
        return [.. found.Select(chunk => new ChunkMatch(
            new Chunk(chunk.Headings, chunk.Text, chunk.FirstPage, chunk.LastPage), 1 - chunk.Distance))];
    }
}
