using System.Text;
using App.Domain.Documents;
using App.Infrastructure.Ai;
using App.Infrastructure.Documents;
using ChunkViewer;

// A learning tool: shows how a PDF is split into chunks and searches them.
// Only the commands that say so call an AI model or save anything.
Console.OutputEncoding = Encoding.UTF8;

if (args.Contains("--search-saved"))
{
    return await SearchSavedAsync(OptionValue("--search-saved"));
}

if (args.Length == 0 || !File.Exists(args[0]))
{
    Console.WriteLine("""
        Shows how a PDF is split into chunks.

        dotnet run --project tools/ChunkViewer -- <file.pdf> [options]

          --page 31            only chunks that include this page
          --find "text"        only chunks that contain this text
          --headings           show the headings that were found, not the chunks
          --fixed              cut every 300 words and ignore headings, to compare
          --search "question"  the 5 chunks closest in meaning; sends the text to OpenRouter
          --save               embed the chunks once and save them in the local database

        dotnet run --project tools/ChunkViewer -- --search-saved "question"

          the 5 closest saved chunks; sends only the question to OpenRouter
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

if (args.Contains("--search"))
{
    return await SearchAsync(chunks, OptionValue("--search"));
}

if (args.Contains("--save"))
{
    return await SaveAsync(Path.GetFileName(args[0]), chunks);
}

var page = int.TryParse(OptionValue("--page"), out var number) ? number : (int?)null;
var find = OptionValue("--find");
for (var i = 0; i < chunks.Count; i++)
{
    var chunk = chunks[i];
    if ((page is null || (chunk.FirstPage <= page && page <= chunk.LastPage))
        && (find is null || chunk.Text.Contains(find, StringComparison.OrdinalIgnoreCase)))
    {
        Print($"Chunk {i + 1}", chunk);
    }
}

var sizes = chunks.Select(chunk => Chunker.CountWords(chunk.Text)).Order().ToList();
Console.WriteLine($"{chunks.Count} chunks in the document. Words: smallest {sizes[0]}, middle {sizes[sizes.Count / 2]}, largest {sizes[^1]}.");
return 0;

static async Task<int> SearchAsync(IReadOnlyList<Chunk> chunks, string? question)
{
    if (string.IsNullOrWhiteSpace(question) || CreateEmbedder() is not { } embedder)
    {
        return MissingInput();
    }

    var embeddedChunks = await embedder.EmbedAsync(chunks, CancellationToken.None);
    var embeddedQuestion = await embedder.EmbedAsync(question, CancellationToken.None);

    PrintMatches(ChunkSearch.Closest(embeddedQuestion, embeddedChunks, count: 5));
    Console.WriteLine($"Compared the question with {chunks.Count} chunks. Each embedding has {embeddedQuestion.Length} numbers.");
    return 0;
}

static async Task<int> SaveAsync(string name, IReadOnlyList<Chunk> chunks)
{
    if (CreateEmbedder() is not { } embedder)
    {
        return MissingInput();
    }

    Console.WriteLine(await SavedDocuments.SaveAsync(name, chunks, embedder)
        ? $"Saved {name} with {chunks.Count} chunks."
        : $"{name} is already saved, so nothing was sent or changed.");
    return 0;
}

static async Task<int> SearchSavedAsync(string? question)
{
    if (string.IsNullOrWhiteSpace(question) || CreateEmbedder() is not { } embedder)
    {
        return MissingInput();
    }

    var embeddedQuestion = await embedder.EmbedAsync(question, CancellationToken.None);
    var matches = await SavedDocuments.SearchAsync(embeddedQuestion);

    PrintMatches(matches);
    if (matches.Count == 0)
    {
        Console.WriteLine("Nothing is saved yet. Save a PDF first with --save.");
    }

    return 0;
}

static ChunkEmbedder? CreateEmbedder() =>
    Environment.GetEnvironmentVariable("OPENROUTER_API_KEY") is { Length: > 0 } apiKey
        ? new ChunkEmbedder(OpenRouter.CreateEmbeddingGenerator(apiKey))
        : null;

static int MissingInput()
{
    Console.WriteLine("Write a question after the search option, and set the environment variable OPENROUTER_API_KEY.");
    return 1;
}

static void PrintMatches(IEnumerable<ChunkMatch> matches)
{
    foreach (var match in matches)
    {
        Print($"Score {match.Score:0.000}", match.Chunk);
    }
}

static void Print(string title, Chunk chunk) =>
    Console.WriteLine($"""
        ━━━ {title} · page {Pages(chunk)} · {Chunker.CountWords(chunk.Text)} words ━━━
        {string.Join(" › ", chunk.Headings)}

        {chunk.Text}

        """);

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
