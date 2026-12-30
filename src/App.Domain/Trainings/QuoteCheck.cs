using System.Text;
using App.Domain.Documents;

namespace App.Domain.Trainings;

/// <summary>
/// Checks that a quote given by the AI really is in the document (REQ-TRN-001). This is plain text
/// comparison, so a rule invented by the AI cannot pass.
/// </summary>
public sealed class QuoteCheck
{
    private const int MinimumLength = 15;

    private readonly string _text;
    private readonly List<(int Start, int PageNumber)> _pageStarts = [];

    public QuoteCheck(IEnumerable<DocumentElement> elements)
    {
        var text = new StringBuilder();
        foreach (var element in elements)
        {
            _pageStarts.Add((text.Length, element.PageNumber));
            text.Append(Normalize(element.Text));
        }

        _text = text.ToString();
    }

    /// <summary>Gives the page where the quote starts, or null when the document does not contain it.</summary>
    public int? FindPage(string quote)
    {
        var normalized = Normalize(quote);
        var start = normalized.Length < MinimumLength ? -1 : _text.IndexOf(normalized, StringComparison.Ordinal);
        return start < 0 ? null : _pageStarts.Last(page => page.Start <= start).PageNumber;
    }

    // Keeps letters and digits only: PDFs and AI models differ in spaces, line breaks, quotes and bullets.
    private static string Normalize(string text) =>
        string.Concat(text.Where(char.IsLetterOrDigit)).ToUpperInvariant();
}
