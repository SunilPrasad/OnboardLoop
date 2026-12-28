using App.Domain.Documents;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.DocumentLayoutAnalysis.PageSegmenter;
using UglyToad.PdfPig.DocumentLayoutAnalysis.ReadingOrderDetector;
using UglyToad.PdfPig.DocumentLayoutAnalysis.WordExtractor;

namespace App.Infrastructure.Documents;

/// <summary>Reads the headings and paragraphs of a PDF, with their page numbers (REQ-DOC-001).</summary>
public static class PdfDocumentReader
{
    /// <returns>The elements in reading order. Empty when the PDF has no text, such as a scan.</returns>
    public static IReadOnlyList<DocumentElement> Read(Stream pdf)
    {
        using var document = PdfDocument.Open(pdf);
        return LineInterpreter.Interpret([.. document.GetPages().SelectMany(ReadLines)]);
    }

    private static IEnumerable<TextLine> ReadLines(Page page)
    {
        var words = NearestNeighbourWordExtractor.Instance.GetWords(page.Letters);
        var blocks = DocstrumBoundingBoxes.Instance.GetBlocks(words);
        return UnsupervisedReadingOrderDetector.Instance.Get(blocks)
            .SelectMany(block => block.TextLines
                .Where(line => !string.IsNullOrWhiteSpace(line.Text))
                .Select((line, index) => ToTextLine(line, page.Number, startsBlock: index == 0)));
    }

    private static TextLine ToTextLine(UglyToad.PdfPig.DocumentLayoutAnalysis.TextLine line, int pageNumber, bool startsBlock)
    {
        // The most common size, so a large bullet does not make its line look like a heading.
        var letters = line.Words.SelectMany(word => word.Letters).ToList();
        var fontSize = letters.GroupBy(letter => letter.PointSize).MaxBy(group => group.Count())!.Key;
        return new TextLine(line.Text.Trim(), fontSize, letters.Count, pageNumber, letters[0].StartBaseLine.Y, startsBlock);
    }
}
