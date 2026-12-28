namespace App.Domain.Documents;

/// <summary>One piece of a document in reading order: a heading or a paragraph.</summary>
public abstract record DocumentElement(string Text, int PageNumber);
