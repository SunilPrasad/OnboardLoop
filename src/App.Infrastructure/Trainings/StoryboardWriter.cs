using App.Domain.Trainings;
using App.Infrastructure.Ai;
using Microsoft.Extensions.AI;

namespace App.Infrastructure.Trainings;

/// <summary>A storyboard to review, and everything the creator should look at first.</summary>
public sealed record StoryboardDraft(
    Storyboard Storyboard, IReadOnlyList<string> Problems, IReadOnlyList<string> ReviewComments);

/// <summary>
/// Turns one approved lesson into the script of an animated lesson (REQ-TRN-002). When code finds mistakes, the
/// AI gets one chance to correct them.
/// </summary>
public sealed class StoryboardWriter(IChatClient chat, Action<string> report)
{
    private readonly StructuredChat _chat = new(chat);

    public async Task<StoryboardDraft> WriteAsync(Training training, Lesson lesson, CancellationToken cancellationToken)
    {
        var used = lesson.Objectives.SelectMany(objective => objective.KeyPointNumbers).ToHashSet();
        var material = $"""
            {TrainingText.Write(training.KeyPoints.Where(point => used.Contains(point.Number)))}

            Approved lesson:
            {StructuredChat.ToJson(lesson)}
            """;

        report("1/2 Writing the storyboard...");
        var storyboard = await _chat.AskAsync<Storyboard>(Prompts.WriteStoryboard, material, cancellationToken);
        var problems = StoryboardCheck.FindProblems(storyboard, lesson);
        if (problems.Count > 0)
        {
            report($"    Code found {problems.Count} mistakes. Asking the AI to correct them...");
            storyboard = await _chat.AskAsync<Storyboard>(
                Prompts.WriteStoryboard,
                $"""
                {material}

                Your storyboard:
                {StructuredChat.ToJson(storyboard)}

                Correct these mistakes and keep everything else:
                - {string.Join("\n- ", problems)}
                """,
                cancellationToken);
            problems = StoryboardCheck.FindProblems(storyboard, lesson);
        }

        report("2/2 Checking the storyboard against the document...");
        var review = await _chat.AskAsync<ReviewAnswer>(
            Prompts.ReviewStoryboard, $"{material}\n\nStoryboard:\n{StructuredChat.ToJson(storyboard)}", cancellationToken);

        report($"Done. {_chat.Usage}");
        return new StoryboardDraft(
            storyboard, problems, [.. review.Problems.Select(problem => $"{problem.Where}: {problem.Problem}")]);
    }
}
