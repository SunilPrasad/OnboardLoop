namespace App.Domain.Documents;

/// <summary>How big chunks are, in words.</summary>
public sealed record ChunkSize
{
    public ChunkSize(int targetWords, int maximumWords, int overlapWords)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(targetWords, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(maximumWords, targetWords);
        ArgumentOutOfRangeException.ThrowIfNegative(overlapWords);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(overlapWords, targetWords);

        TargetWords = targetWords;
        MaximumWords = maximumWords;
        OverlapWords = overlapWords;
    }

    /// <summary>The starting values from REQ-DOC-001.</summary>
    public static ChunkSize Default { get; } = new(targetWords: 300, maximumWords: 400, overlapWords: 40);

    public int TargetWords { get; }

    public int MaximumWords { get; }

    public int OverlapWords { get; }
}
