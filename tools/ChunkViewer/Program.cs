using System.Text;
using App.Domain.Documents;
using App.Infrastructure.Documents;

// A learning tool: shows how a PDF is split into chunks. It calls no AI and saves nothing.
Console.OutputEncoding = Encoding.UTF8;

if (args.Length == 0 || !File.Exists(args[0]))
{
    Console.WriteLine("""
        Shows how a PDF is split into chunks.

        dotnet run --project tools/ChunkViewer -- <file.pdf> [options]

          --page 31      only chunks that include this page
          --find "text"  only chunks that contain this text
          --headings     show the headings that were found, not the chunks
          --fixed        cut every 300 words and ignore headings, to compare
        """);
    return 1;
}

using var file = File.OpenRead(args[0]);
var elements = PdfDocumentReader.Read(file);
if (elements.Count == 0)
{
    Console.WriteLine("No text was found. The PDF may be a scan, which is not supported yet.");
    return 1;
}

if (args.Contains("--headings"))
{
    foreach (var heading in elements.OfType<Heading>())
    {
        Console.WriteLine($"{heading.PageNumber,4}  {new string(' ', (heading.Level - 1) * 3)}{heading.Text}");
    }

    return 0;
}

var chunks = args.Contains("--fixed")
    ? SplitByWordCount(elements, ChunkSize.Default.TargetWords)
    : Chunker.Split(elements, ChunkSize.Default);

var page = int.TryParse(OptionValue("--page"), out var number) ? number : (int?)null;
var find = OptionValue("--find");
for (var i = 0; i < chunks.Count; i++)
{
    var chunk = chunks[i];
    if ((page is null || (chunk.FirstPage <= page && page <= chunk.LastPage))
        && (find is null || chunk.Text.Contains(find, StringComparison.OrdinalIgnoreCase)))
    {
        Console.WriteLine($"""
            ━━━ Chunk {i + 1} · page {Pages(chunk)} · {Chunker.CountWords(chunk.Text)} words ━━━
            {string.Join(" › ", chunk.Headings)}

            {chunk.Text}

            """);
    }
}

var sizes = chunks.Select(chunk => Chunker.CountWords(chunk.Text)).Order().ToList();
Console.WriteLine($"{chunks.Count} chunks in the document. Words: smallest {sizes[0]}, middle {sizes[sizes.Count / 2]}, largest {sizes[^1]}.");
return 0;

string? OptionValue(string name)
{
    var index = Array.IndexOf(args, name);
    return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
}

static string Pages(Chunk chunk) =>
    chunk.FirstPage == chunk.LastPage ? $"{chunk.FirstPage}" : $"{chunk.FirstPage}–{chunk.LastPage}";

static IReadOnlyList<Chunk> SplitByWordCount(IReadOnlyList<DocumentElement> elements, int words) =>
    [.. elements
        .SelectMany(element => element.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(word => (word, element.PageNumber)))
        .Chunk(words)
        .Select(chunk => new Chunk([], string.Join(' ', chunk.Select(item => item.word)), chunk[0].PageNumber, chunk[^1].PageNumber))];
