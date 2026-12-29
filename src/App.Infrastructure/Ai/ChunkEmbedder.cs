using App.Domain.Documents;
using Microsoft.Extensions.AI;

namespace App.Infrastructure.Ai;

/// <summary>Turns chunks and questions into embeddings, always with the same model (REQ-DOC-002).</summary>
public sealed class ChunkEmbedder(IEmbeddingGenerator<string, Embedding<float>> generator)
{
    // Keeps each request well below the model's limit of 300,000 tokens.
    private const int ChunksPerRequest = 100;

    public async Task<IReadOnlyList<EmbeddedChunk>> EmbedAsync(
        IReadOnlyList<Chunk> chunks, CancellationToken cancellationToken)
    {
        var embedded = new List<EmbeddedChunk>(chunks.Count);
        foreach (var batch in chunks.Chunk(ChunksPerRequest))
        {
            var embeddings = await generator.GenerateAsync(
                batch.Select(chunk => chunk.TextWithHeadings), cancellationToken: cancellationToken);
            if (embeddings.Count != batch.Length)
            {
                throw new InvalidOperationException(
                    $"Asked for {batch.Length} embeddings but received {embeddings.Count}.");
            }

            embedded.AddRange(batch.Zip(embeddings, (chunk, embedding) => new EmbeddedChunk(chunk, embedding.Vector)));
        }

        return embedded;
    }

    public Task<ReadOnlyMemory<float>> EmbedAsync(string question, CancellationToken cancellationToken) =>
        generator.GenerateVectorAsync(question, cancellationToken: cancellationToken);
}
