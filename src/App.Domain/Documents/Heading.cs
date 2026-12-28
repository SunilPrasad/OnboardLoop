namespace App.Domain.Documents;

/// <summary>A heading. Level 1 is the outermost.</summary>
public sealed record Heading(string Text, int PageNumber, int Level) : DocumentElement(Text, PageNumber);
