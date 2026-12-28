using App.Domain.Documents;

namespace App.Domain.Tests.Documents;

public sealed class ChunkerTests
{
    private static readonly ChunkSize _small = new(targetWords: 20, maximumWords: 30, overlapWords: 6);

    [Fact, Trait("AC", "AC-DOC-001.3")]
    public void Hospital_and_nursing_prices_stay_in_separate_chunks()
    {
        DocumentElement[] elements =
        [
            new Heading("Find out what Medicare covers", 27, 1),
            new Heading("Inpatient hospital care", 29, 2),
            new Paragraph("Days 61–90: You pay $434 each day.", 30),
            new Heading("Skilled nursing facility care", 31, 2),
            new Paragraph("Days 21–100: You pay $217 each day.", 31),
        ];

        var chunks = Chunker.Split(elements, ChunkSize.Default);

        chunks.Should().HaveCount(2);
        chunks[0].Text.Should().Contain("$434").And.NotContain("$217");
        chunks[1].Text.Should().Contain("$217").And.NotContain("$434");
    }

    [Fact, Trait("AC", "AC-DOC-001.6")]
    public void Chunk_carries_its_open_headings_and_drops_the_closed_ones()
    {
        DocumentElement[] elements =
        [
            new Heading("Costs", 1, 1),
            new Heading("Hospital", 1, 2),
            new Heading("Deductible", 1, 3),
            new Paragraph("First.", 1),
            new Heading("Nursing", 2, 2),
            new Paragraph("Second.", 2),
            new Heading("Appeals", 3, 1),
            new Paragraph("Third.", 3),
        ];

        var chunks = Chunker.Split(elements, ChunkSize.Default);

        chunks.Select(p => string.Join(" > ", p.Headings))
            .Should().Equal("Costs > Hospital > Deductible", "Costs > Nursing", "Appeals");
    }

    [Fact, Trait("AC", "AC-DOC-001.6")]
    public void Chunk_knows_its_first_and_last_page()
    {
        var chunks = Chunker.Split(
            [new Heading("Costs", 4, 1), new Paragraph("Starts here.", 4), new Paragraph("Ends here.", 5)],
            ChunkSize.Default);

        chunks.Should().ContainSingle();
        chunks[0].FirstPage.Should().Be(4);
        chunks[0].LastPage.Should().Be(5);
    }

    [Fact, Trait("AC", "AC-DOC-001.4")]
    public void Section_that_fits_the_maximum_stays_whole()
    {
        var chunks = Chunker.Split([Sentences("a", 3), Sentences("b", 3)], _small);

        chunks.Should().ContainSingle();
    }

    [Fact, Trait("AC", "AC-DOC-001.4")]
    public void Long_section_is_cut_between_paragraphs()
    {
        var chunks = Chunker.Split([Sentences("a", 4), Sentences("b", 4)], _small);

        chunks.Should().HaveCount(2);
        chunks[0].Text.Should().Be(Sentences("a", 4).Text);
        chunks[1].Text.Should().EndWith(Sentences("b", 4).Text);
    }

    [Fact, Trait("AC", "AC-DOC-001.4")]
    public void Long_paragraph_is_cut_between_sentences_and_never_exceeds_the_maximum()
    {
        var chunks = Chunker.Split([Sentences("a", 30)], _small);

        chunks.Should().HaveCountGreaterThan(5);
        chunks.Should().OnlyContain(p => Chunker.CountWords(p.Text) <= _small.MaximumWords);
        chunks.Should().OnlyContain(p => p.Text.EndsWith('.') && p.Text.StartsWith("Word"));
    }

    [Fact, Trait("AC", "AC-DOC-001.4")]
    public void Text_without_sentence_ends_still_respects_the_maximum()
    {
        var chunks = Chunker.Split([new Paragraph(string.Join(' ', Enumerable.Repeat("cell", 100)), 1)], _small);

        chunks.Should().OnlyContain(p => Chunker.CountWords(p.Text) <= _small.MaximumWords);
        chunks.Sum(p => Chunker.CountWords(p.Text)).Should().Be(100);
    }

    [Fact, Trait("AC", "AC-DOC-001.5")]
    public void Next_chunk_starts_with_the_last_sentence_of_the_one_before()
    {
        var chunks = Chunker.Split([Sentences("a", 12)], _small);

        for (var i = 1; i < chunks.Count; i++)
        {
            var lastSentence = chunks[i - 1].Text.Split(". ")[^1];
            chunks[i].Text.Should().StartWith(lastSentence);
        }
    }

    [Fact, Trait("AC", "AC-DOC-001.5")]
    public void Nothing_is_repeated_between_sections()
    {
        var chunks = Chunker.Split(
            [new Heading("One", 1, 1), Sentences("a", 3), new Heading("Two", 1, 1), Sentences("b", 3)], _small);

        chunks[1].Text.Should().Be(Sentences("b", 3).Text);
    }

    [Fact, Trait("AC", "AC-DOC-001.7")]
    public void Document_without_text_gives_no_chunks()
    {
        Chunker.Split([], ChunkSize.Default).Should().BeEmpty();
        Chunker.Split([new Heading("Only a heading", 1, 1)], ChunkSize.Default).Should().BeEmpty();
    }

    // Each sentence has five words, for example "Word a1 of the text."
    private static Paragraph Sentences(string name, int count) =>
        new(string.Join(' ', Enumerable.Range(1, count).Select(i => $"Word {name}{i} of the text.")), 1);
}
