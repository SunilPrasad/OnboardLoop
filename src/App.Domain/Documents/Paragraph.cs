namespace App.Domain.Documents;

/// <summary>A paragraph or one item of a list.</summary>
public sealed record Paragraph(string Text, int PageNumber) : DocumentElement(Text, PageNumber);
