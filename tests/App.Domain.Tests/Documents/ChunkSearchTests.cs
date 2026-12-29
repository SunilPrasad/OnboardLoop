using App.Domain.Documents;

namespace App.Domain.Tests.Documents;

public sealed class ChunkSearchTests
{
    [Fact, Trait("AC", "AC-DOC-002.2")]
    public void Closest_chunks_come_first()
    {
        EmbeddedChunk[] chunks =
        [
            Embedded("unrelated", 0, 1),
            Embedded("same meaning", 2, 0),
            Embedded("similar", 1, 1),
        ];

        var matches = ChunkSearch.Closest(new float[] { 1, 0 }, chunks, count: 2);

        matches.Select(match => match.Chunk.Text).Should().Equal("same meaning", "similar");
        matches[0].Score.Should().BeApproximately(1, 0.0001);
        matches[1].Score.Should().BeApproximately(0.7071, 0.0001);
    }

    [Fact, Trait("AC", "AC-DOC-002.2")]
    public void Embeddings_of_different_lengths_cannot_be_compared()
    {
        var compare = () => ChunkSearch.CosineSimilarity([1, 0], [1, 0, 0]);

        compare.Should().Throw<ArgumentException>();
    }

    [Fact, Trait("AC", "AC-DOC-002.2")]
    public void Empty_embedding_scores_zero() =>
        ChunkSearch.CosineSimilarity([0, 0], [1, 0]).Should().Be(0);

    [Fact, Trait("AC", "AC-DOC-002.1")]
    public void Text_to_embed_starts_with_the_headings()
    {
        var chunk = new Chunk(["Costs", "Nursing"], "You pay $217 each day.", 31, 31);

        chunk.TextWithHeadings.Should().Be("Costs › Nursing\nYou pay $217 each day.");
    }

    private static EmbeddedChunk Embedded(string text, params float[] embedding) =>
        new(new Chunk([], text, 1, 1), embedding);
}
