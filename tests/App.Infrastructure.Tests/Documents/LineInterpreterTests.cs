using App.Domain.Documents;
using App.Infrastructure.Documents;

namespace App.Infrastructure.Tests.Documents;

public sealed class LineInterpreterTests
{
    [Fact, Trait("AC", "AC-DOC-001.1")]
    public void Heading_on_two_lines_becomes_one_heading()
    {
        var elements = LineInterpreter.Interpret(
            [Line("Find out what", 30, 600, startsBlock: true), Line("Medicare covers", 30, 564, startsBlock: true), Line("Body text is much longer than this.", 11, 500, startsBlock: true)]);

        elements[0].Should().Be(new Heading("Find out what Medicare covers", 1, 1));
    }

    [Fact, Trait("AC", "AC-DOC-001.1")]
    public void Nearly_equal_heading_sizes_share_a_level()
    {
        var elements = LineInterpreter.Interpret(
        [
            Line("Contents", 31, 700, startsBlock: true),
            Line("Costs", 30, 600, startsBlock: true),
            Line("Hospital", 14, 500, startsBlock: true),
            Line("Body text is much longer than any of the headings.", 11, 400, startsBlock: true),
        ]);

        elements.OfType<Heading>().Select(heading => heading.Level).Should().Equal(1, 1, 2);
    }

    [Fact, Trait("AC", "AC-DOC-001.1")]
    public void List_items_become_separate_paragraphs()
    {
        var elements = LineInterpreter.Interpret(
            [Line("You pay:", 11, 600, startsBlock: true), Line("• Days 1–20: $0", 11, 586), Line("each day", 11, 572), Line("• Days 21–100: $217", 11, 558)]);

        elements.Select(element => element.Text)
            .Should().Equal("You pay:", "• Days 1–20: $0 each day", "• Days 21–100: $217");
    }

    [Fact, Trait("AC", "AC-DOC-001.1")]
    public void Long_large_text_is_not_a_heading()
    {
        var introduction = string.Join(' ', Enumerable.Repeat("word", 40));

        var elements = LineInterpreter.Interpret(
            [Line(introduction, 14, 600, startsBlock: true), Line(string.Concat(Enumerable.Repeat("Body text. ", 40)), 11, 500, startsBlock: true)]);

        elements[0].Should().BeOfType<Paragraph>();
    }

    [Fact, Trait("AC", "AC-DOC-001.1")]
    public void Two_headings_with_space_between_them_stay_separate()
    {
        var elements = LineInterpreter.Interpret(
            [Line("Hospital", 14, 600, startsBlock: true), Line("Nursing", 14, 560, startsBlock: true), Line("Body text is much longer than this.", 11, 500, startsBlock: true)]);

        elements.OfType<Heading>().Select(heading => heading.Text).Should().Equal("Hospital", "Nursing");
    }

    [Fact, Trait("AC", "AC-DOC-001.2")]
    public void Page_number_printed_apart_from_the_page_header_is_left_out()
    {
        var lines = Enumerable.Range(1, 3).SelectMany(page => new[]
        {
            Line("Section 2: Costs", 10, 750, startsBlock: true) with { PageNumber = page },
            Line($"{page}", 10, 749, startsBlock: true) with { PageNumber = page },
            Line($"Text of page {page}.", 11, 700, startsBlock: true) with { PageNumber = page },
            Line($"More about topic {(char)('a' + page)}.", 11, 680, startsBlock: true) with { PageNumber = page },
        });

        var elements = LineInterpreter.Interpret([.. lines]);

        elements.Should().HaveCount(6).And.OnlyContain(element => element.Text.Contains("page") || element.Text.Contains("topic"));
    }

    private static TextLine Line(string text, double fontSize, double height, bool startsBlock = false) =>
        new(text, fontSize, text.Length, PageNumber: 1, height, startsBlock);
}
