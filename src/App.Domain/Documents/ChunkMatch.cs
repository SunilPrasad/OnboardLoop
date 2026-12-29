namespace App.Domain.Documents;

/// <summary>A chunk found by a search.</summary>
/// <param name="Chunk">The chunk.</param>
/// <param name="Score">How close its meaning is to the question. Closer to 1 means more similar.</param>
public sealed record ChunkMatch(Chunk Chunk, double Score);
