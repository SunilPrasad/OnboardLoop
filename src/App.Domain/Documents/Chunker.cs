using System.Text.RegularExpressions;

namespace App.Domain.Documents;

/// <summary>Splits a document into chunks without mixing sections (REQ-DOC-001).</summary>
public static partial class Chunker
{
    public static IReadOnlyList<Chunk> Split(IEnumerable<DocumentElement> elements, ChunkSize size)
    {
        var chunks = new List<Chunk>();
        var openHeadings = new List<Heading>();
        var section = new List<Paragraph>();

        foreach (var element in elements)
        {
            if (element is Paragraph paragraph)
            {
                section.Add(paragraph);
            }
            else if (element is Heading heading)
            {
                chunks.AddRange(SplitSection(openHeadings, section, size));
                section.Clear();

                // A new heading ends every open section at its own level or deeper.
                openHeadings.RemoveAll(open => open.Level >= heading.Level);
                openHeadings.Add(heading);
            }
        }

        chunks.AddRange(SplitSection(openHeadings, section, size));
        return chunks;
    }

    public static int CountWords(string text) =>
        text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;

    private static List<Chunk> SplitSection(List<Heading> openHeadings, List<Paragraph> section, ChunkSize size)
    {
        var headings = openHeadings.Select(heading => heading.Text).ToArray();
        var paragraphs = section.Select(ToSentences).Where(sentences => sentences.Count > 0).ToList();

        if (paragraphs.Sum(CountWords) <= size.MaximumWords)
        {
            return paragraphs.Count == 0 ? [] : [ToChunk(headings, [.. paragraphs.SelectMany(p => p)])];
        }

        var chunks = new List<Chunk>();
        var current = new List<Sentence>();
        var repeatedCount = 0;

        // Whole paragraphs stay together when they fit; a longer one is added sentence by sentence.
        var longestWholeParagraph = size.MaximumWords - size.OverlapWords;
        var units = paragraphs.SelectMany(paragraph => CountWords(paragraph) <= longestWholeParagraph
            ? [paragraph]
            : paragraph.SelectMany(sentence => CutToFit(sentence, longestWholeParagraph)).Select(s => new List<Sentence> { s }));

        foreach (var unit in units)
        {
            var words = CountWords(current);
            var hasNewText = current.Count > repeatedCount;
            if (hasNewText && (words >= size.TargetWords || words + CountWords(unit) > size.MaximumWords))
            {
                chunks.Add(ToChunk(headings, current));
                current = LastWords(current, size.OverlapWords);
                repeatedCount = current.Count;
            }

            current.AddRange(unit);
        }

        chunks.Add(ToChunk(headings, current));
        return chunks;
    }

    private static List<Sentence> ToSentences(Paragraph paragraph) =>
        [.. SentenceEnd().Split(paragraph.Text.Trim())
            .Where(text => text.Length > 0)
            .Select((text, index) => new Sentence(text, paragraph.PageNumber, StartsParagraph: index == 0))];

    // Only for text without sentence ends, such as a very long table row.
    private static IEnumerable<Sentence> CutToFit(Sentence sentence, int maximumWords) =>
        sentence.Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Chunk(maximumWords)
            .Select((words, index) => sentence with
            {
                Text = string.Join(' ', words),
                StartsParagraph = sentence.StartsParagraph && index == 0,
            });

    // Repeats whole sentences only. None are repeated when the last one is longer than the overlap.
    private static List<Sentence> LastWords(List<Sentence> sentences, int overlapWords)
    {
        var repeated = new List<Sentence>();
        var words = 0;
        for (var i = sentences.Count - 1; i > 0; i--)
        {
            words += CountWords(sentences[i].Text);
            if (words > overlapWords)
            {
                break;
            }

            repeated.Insert(0, sentences[i]);
        }

        return repeated;
    }

    private static int CountWords(List<Sentence> sentences) => sentences.Sum(sentence => CountWords(sentence.Text));

    private static Chunk ToChunk(string[] headings, List<Sentence> sentences)
    {
        var text = string.Concat(sentences.Select((sentence, index) =>
            (index == 0 ? "" : sentence.StartsParagraph ? "\n" : " ") + sentence.Text));
        return new Chunk(headings, text, sentences[0].PageNumber, sentences[^1].PageNumber);
    }

    [GeneratedRegex(@"(?<=[.!?][""”’)]?)\s+(?=[""“(]?\p{Lu})")]
    private static partial Regex SentenceEnd();

    private sealed record Sentence(string Text, int PageNumber, bool StartsParagraph);
}
