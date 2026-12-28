using System.Text.RegularExpressions;
using App.Domain.Documents;

namespace App.Infrastructure.Documents;

/// <summary>Works out which printed lines are headings, paragraphs or repeated page headers.</summary>
internal static partial class LineInterpreter
{
    // Text at least 10% larger than the body text is a heading.
    private const double HeadingSizeRatio = 1.1;

    // Heading sizes within 7% of each other are the same level, because designers vary them slightly.
    private const double SameLevelRatio = 0.93;

    // Longer large text is an introduction or a quotation, not a heading.
    private const int MaximumHeadingWords = 25;

    // The lines of one heading are closer together than this many times the font size.
    private const double HeadingLineSpacing = 1.5;

    // Text this close in height, in points, is on the same printed line.
    private const double SameLineTolerance = 2;

    // A page header or footer appears on at least this many pages.
    private const int RepeatedPageCount = 3;

    public static IReadOnlyList<DocumentElement> Interpret(IReadOnlyList<TextLine> lines)
    {
        var content = RemoveRepeatedEdges(lines);
        if (content.Count == 0)
        {
            return [];
        }

        var bodySize = content.GroupBy(line => Math.Round(line.FontSize, 1))
            .MaxBy(group => group.Sum(line => line.LetterCount))!.Key;
        var blocks = ToBlocks(content, bodySize * HeadingSizeRatio);
        var levels = FindLevels(blocks.Where(block => block.IsHeading).Select(block => block.FontSize));

        return [.. blocks.Select(block => block.IsHeading
            ? (DocumentElement)new Heading(block.Text, block.PageNumber, levels[block.FontSize])
            : new Paragraph(block.Text, block.PageNumber))];
    }

    // Page numbers differ, so digits are ignored when comparing the highest and lowest lines of the pages.
    private static List<TextLine> RemoveRepeatedEdges(IReadOnlyList<TextLine> lines)
    {
        var edges = lines.GroupBy(line => line.PageNumber)
            .SelectMany(FindEdges)
            .ToList();
        var repeated = edges.GroupBy(WithoutDigits)
            .Where(group => group.Select(line => line.PageNumber).Distinct().Count() >= RepeatedPageCount)
            .SelectMany(group => group)
            .ToHashSet(ReferenceEqualityComparer.Instance);
        return [.. lines.Where(line => !repeated.Contains(line))];
    }

    // A header can be several separate texts on one line, such as a title and a page number.
    private static IEnumerable<TextLine> FindEdges(IEnumerable<TextLine> page)
    {
        var highest = page.Max(line => line.Height);
        var lowest = page.Min(line => line.Height);
        return page.Where(line =>
            highest - line.Height <= SameLineTolerance || line.Height - lowest <= SameLineTolerance);
    }

    private static string WithoutDigits(TextLine line) => Digits().Replace(line.Text, "").Trim();

    private static List<Block> ToBlocks(List<TextLine> lines, double headingSize)
    {
        var blocks = new List<Block>();
        foreach (var line in lines)
        {
            var size = Math.Round(line.FontSize, 1);
            var isHeading = size >= headingSize;
            var previous = blocks.LastOrDefault();

            var continuesBlock = previous is not null
                && previous.IsHeading == isHeading
                && (isHeading
                    ? ContinuesHeading(previous, line, size)
                    : !line.StartsBlock && !StartsListItem().IsMatch(line.Text));
            if (continuesBlock)
            {
                blocks[^1] = previous! with { Text = $"{previous.Text} {line.Text}", Height = line.Height };
            }
            else
            {
                blocks.Add(new Block(line.Text, size, line.PageNumber, line.Height, isHeading));
            }
        }

        return [.. blocks.Select(block => block with
        {
            IsHeading = block.IsHeading
                && block.Text.Any(char.IsLetter)
                && Chunker.CountWords(block.Text) <= MaximumHeadingWords,
        })];
    }

    // The PDF library can put the lines of one large heading in separate blocks, so their distance decides.
    private static bool ContinuesHeading(Block heading, TextLine line, double lineSize) =>
        heading.FontSize == lineSize
        && heading.PageNumber == line.PageNumber
        && Math.Abs(heading.Height - line.Height) <= lineSize * HeadingLineSpacing;

    private static Dictionary<double, int> FindLevels(IEnumerable<double> headingSizes)
    {
        var levels = new Dictionary<double, int>();
        var level = 0;
        var largestInLevel = double.MaxValue;
        foreach (var size in headingSizes.Distinct().OrderDescending())
        {
            if (level == 0 || size < largestInLevel * SameLevelRatio)
            {
                level++;
                largestInLevel = size;
            }

            levels[size] = level;
        }

        return levels;
    }

    [GeneratedRegex(@"\d+")]
    private static partial Regex Digits();

    [GeneratedRegex(@"^[•◦▪■✓✖–]\s*")]
    private static partial Regex StartsListItem();

    private sealed record Block(string Text, double FontSize, int PageNumber, double Height, bool IsHeading);
}
