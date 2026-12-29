namespace App.Domain.Documents;

/// <summary>A chunk with the numbers that represent its meaning.</summary>
public sealed record EmbeddedChunk(Chunk Chunk, ReadOnlyMemory<float> Embedding);
