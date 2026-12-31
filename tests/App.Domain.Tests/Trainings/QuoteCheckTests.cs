using App.Domain.Documents;
using App.Domain.Trainings;

namespace App.Domain.Tests.Trainings;

public sealed class QuoteCheckTests
{
    private readonly QuoteCheck _check = new(
    [
        new Heading("Devices", 1, 1),
        new Paragraph("Report a lost device to the Security", 1),
        new Paragraph("Hotline within one hour – even if you hope to find it.", 2),
        new Paragraph("Make a new dish.", 3),
    ]);

    [Theory, Trait("AC", "AC-TRN-001.2")]
    [InlineData("even if you hope to find it", 2)]
    [InlineData("Make a new dish.", 3)]
    [InlineData("report a lost device\nto the Security Hotline within one hour", 1)]
    public void Quote_is_found_with_its_page_even_when_spacing_or_line_breaks_differ(string quote, int page) =>
        _check.FindPage(quote).Should().Be(page);

    [Theory, Trait("AC", "AC-TRN-001.2")]
    [InlineData("Report a lost device to the Security Hotline within two hours")]
    [InlineData("Lost devices must be reported")]
    [InlineData("one hour")] // Too short to prove anything.
    [InlineData("")]
    public void Changed_invented_or_very_short_quote_is_not_accepted(string quote) =>
        _check.FindPage(quote).Should().BeNull();
}
