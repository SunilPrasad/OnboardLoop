namespace App.Domain.Documents;

/// <summary>A small piece of a document that is searched and given to the AI.</summary>
/// <param name="Headings">The headings above the text, from the outermost to the closest.</param>
/// <param name="Text">The text, including any words repeated from the chunk before.</param>
/// <param name="FirstPage">The page where the text starts.</param>
/// <param name="LastPage">The page where the text ends.</param>
public sealed record Chunk(IReadOnlyList<string> Headings, string Text, int FirstPage, int LastPage)
{
    /// <summary>The text to embed. The headings are included because they say what the text is about.</summary>
    public string TextWithHeadings => Headings.Count == 0 ? Text : $"{string.Join(" › ", Headings)}\n{Text}";
}
