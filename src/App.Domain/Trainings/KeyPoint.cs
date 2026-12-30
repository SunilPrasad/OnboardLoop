namespace App.Domain.Trainings;

/// <summary>One rule, fact or reason found in a source document.</summary>
/// <param name="Number">Its number within the training, starting at 1.</param>
/// <param name="Statement">The point in plain words.</param>
/// <param name="Quote">The exact words in the document that say it.</param>
/// <param name="PageNumber">The page where the quote starts.</param>
public sealed record KeyPoint(int Number, string Statement, string Quote, int PageNumber);
