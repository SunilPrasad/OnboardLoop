using System.Globalization;
using App.Domain.Documents;
using App.Infrastructure.Ai;
using Microsoft.Extensions.AI;

namespace App.Infrastructure.Tests.Ai;

public sealed class ChunkEmbedderTests
{
    [Fact, Trait("AC", "AC-DOC-002.1")]
    public async Task Every_chunk_gets_its_own_embedding_across_several_requests()
    {
        using var generator = new FakeGenerator();
        var chunks = Enumerable.Range(1, 250)
            .Select(number => new Chunk(["Costs"], number.ToString(CultureInfo.InvariantCulture), 1, 1))
            .ToList();

        var embedded = await new ChunkEmbedder(generator).EmbedAsync(chunks, CancellationToken.None);

        embedded.Select(item => item.Chunk).Should().Equal(chunks);
        embedded.Select(item => item.Embedding.Span[0]).Should().Equal(Enumerable.Range(1, 250).Select(n => (float)n));
        generator.Texts[0].Should().Be("Costs\n1");
        generator.Requests.Should().Be(3);
    }

    [Fact, Trait("AC", "AC-DOC-002.1")]
    public async Task Missing_embeddings_are_reported()
    {
        using var generator = new FakeGenerator { DropLast = true };

        var embed = () => new ChunkEmbedder(generator).EmbedAsync([new Chunk([], "1", 1, 1)], CancellationToken.None);

        await embed.Should().ThrowAsync<InvalidOperationException>();
    }

    /// <summary>Stands in for the AI model: the embedding is the number on the last line of the text.</summary>
    private sealed class FakeGenerator : IEmbeddingGenerator<string, Embedding<float>>
    {
        public bool DropLast { get; init; }

        public int Requests { get; private set; }

        public List<string> Texts { get; } = [];

        public Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(
            IEnumerable<string> values, EmbeddingGenerationOptions? options = null, CancellationToken cancellationToken = default)
        {
            var texts = values.ToList();
            Requests++;
            Texts.AddRange(texts);
            var embeddings = texts
                .Select(text => new Embedding<float>(new[] { float.Parse(text.Split('\n')[^1], CultureInfo.InvariantCulture) }))
                .SkipLast(DropLast ? 1 : 0);
            return Task.FromResult(new GeneratedEmbeddings<Embedding<float>>(embeddings));
        }

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }
}
