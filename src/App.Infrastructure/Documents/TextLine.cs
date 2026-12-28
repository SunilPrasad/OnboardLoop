namespace App.Infrastructure.Documents;

/// <summary>One printed line.</summary>
/// <param name="Text">The words on the line.</param>
/// <param name="FontSize">The size used by most of its letters, in points.</param>
/// <param name="LetterCount">How many letters it has.</param>
/// <param name="PageNumber">The page it is on, counted from 1.</param>
/// <param name="Height">The distance from the bottom of the page, in points.</param>
/// <param name="StartsBlock">Whether it is the first line of a block of text.</param>
internal sealed record TextLine(
    string Text, double FontSize, int LetterCount, int PageNumber, double Height, bool StartsBlock);
