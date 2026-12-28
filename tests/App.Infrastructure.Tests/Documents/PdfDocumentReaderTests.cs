using App.Domain.Documents;
using App.Infrastructure.Documents;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace App.Infrastructure.Tests.Documents;

public sealed class PdfDocumentReaderTests
{
    [Fact, Trait("AC", "AC-DOC-001.1")]
    public void Headings_and_paragraphs_are_read_in_order_with_their_pages()
    {
        var elements = Read(
            [new(24, 700, "Allergies"), new(14, 650, "Nuts"), new(11, 620, "Ask the guest first."), new(11, 606, "Then tell the chef.")],
            [new(14, 700, "Milk"), new(11, 670, "Check the label.")]);

        elements.Should().Equal(
            new Heading("Allergies", 1, 1),
            new Heading("Nuts", 1, 2),
            new Paragraph("Ask the guest first. Then tell the chef.", 1),
            new Heading("Milk", 2, 2),
            new Paragraph("Check the label.", 2));
    }

    [Fact, Trait("AC", "AC-DOC-001.2")]
    public void Repeated_page_headers_are_left_out()
    {
        var elements = Read(
            [new(10, 780, "1 Staff guide"), new(11, 700, "First page text.")],
            [new(10, 780, "2 Staff guide"), new(11, 700, "Second page text.")],
            [new(10, 780, "3 Staff guide"), new(11, 700, "Third page text.")]);

        elements.Select(element => element.Text)
            .Should().Equal("First page text.", "Second page text.", "Third page text.");
    }

    [Fact, Trait("AC", "AC-DOC-001.7")]
    public void Pdf_without_text_gives_no_elements() => Read([]).Should().BeEmpty();

    private static IReadOnlyList<DocumentElement> Read(params PrintedLine[][] pages)
    {
        var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);
        foreach (var lines in pages)
        {
            var page = builder.AddPage(PageSize.A4);
            foreach (var line in lines)
            {
                page.AddText(line.Text, line.FontSize, new PdfPoint(60, line.Height), font);
            }
        }

        using var stream = new MemoryStream(builder.Build());
        return PdfDocumentReader.Read(stream);
    }

    private sealed record PrintedLine(double FontSize, double Height, string Text);
}
