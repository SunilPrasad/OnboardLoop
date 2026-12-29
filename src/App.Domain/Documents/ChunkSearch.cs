namespace App.Domain.Documents;

/// <summary>Finds the chunks whose meaning is closest to a question (REQ-DOC-002).</summary>
public static class ChunkSearch
{
    public static IReadOnlyList<ChunkMatch> Closest(
        ReadOnlyMemory<float> question, IEnumerable<EmbeddedChunk> chunks, int count) =>
        [.. chunks
            .Select(item => new ChunkMatch(item.Chunk, CosineSimilarity(question.Span, item.Embedding.Span)))
            .OrderByDescending(match => match.Score)
            .Take(count)];

    /// <summary>
    /// Compares the direction of two embeddings, not their length: 1 is the same direction, 0 is unrelated.
    /// </summary>
    public static double CosineSimilarity(ReadOnlySpan<float> first, ReadOnlySpan<float> second)
    {
        if (first.Length != second.Length)
        {
            throw new ArgumentException("Embeddings from different models cannot be compared.", nameof(second));
        }

        double product = 0, firstSquares = 0, secondSquares = 0;
        for (var i = 0; i < first.Length; i++)
        {
            product += (double)first[i] * second[i];
            firstSquares += (double)first[i] * first[i];
            secondSquares += (double)second[i] * second[i];
        }

        return firstSquares == 0 || secondSquares == 0
            ? 0
            : product / (Math.Sqrt(firstSquares) * Math.Sqrt(secondSquares));
    }
}
