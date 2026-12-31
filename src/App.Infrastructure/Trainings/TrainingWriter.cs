using App.Domain.Trainings;
using App.Infrastructure.Ai;
using Microsoft.Extensions.AI;

namespace App.Infrastructure.Trainings;

/// <summary>What the training is for. Written by the creator.</summary>
public sealed record TrainingRequest(string Audience, string Goal);

/// <summary>A training to review, and everything the creator should look at first.</summary>
public sealed record TrainingDraft(
    Training Training,
    IReadOnlyList<LeftOutKeyPoint> LeftOut,
    IReadOnlyList<string> RejectedQuotes,
    IReadOnlyList<string> Problems,
    IReadOnlyList<string> ReviewComments);

public sealed record LeftOutKeyPoint(int KeyPointNumber, string Reason);

/// <summary>
/// Turns a document into a training (REQ-TRN-001). Each step has one job and passes its result to the next:
/// find key points, plan, write lessons, write the quiz, review. The AI reads the PDF file itself, so it also
/// sees tables and pictures. Our own reading of the text is used only to check the AI's quotes.
/// </summary>
public sealed class TrainingWriter(IChatClient chat, Action<string> report)
{
    private const int MinimumQuizQuestions = 10;

    private readonly StructuredChat _chat = new(chat);

    public async Task<TrainingDraft> WriteAsync(
        ReadOnlyMemory<byte> pdf, QuoteCheck quoteCheck, TrainingRequest request, CancellationToken cancellationToken)
    {
        report("1/5 Reading the document and listing its key points...");
        var found = await _chat.AskAsync<KeyPointsAnswer>(
            Prompts.FindKeyPoints,
            [new DataContent(pdf, "application/pdf") { Name = "document.pdf" }, new TextContent("List the key points of this document.")],
            cancellationToken);
        var (keyPoints, rejected) = CheckQuotes(found.KeyPoints, quoteCheck);

        report($"2/5 Planning lessons from {keyPoints.Count} key points...");
        var plan = await _chat.AskAsync<PlanAnswer>(
            Prompts.Plan, $"{ToText(request)}\n\n{TrainingText.Write(keyPoints)}", cancellationToken);
        var planned = NumberObjectives(plan);

        report($"3/5 Writing {planned.Count} lessons...");
        var lessons = await Task.WhenAll(planned.Select(
            lesson => WriteLessonAsync(lesson, planned, keyPoints, request, cancellationToken)));

        report("4/5 Writing the full quiz...");
        var objectiveCount = lessons.Sum(lesson => lesson.Objectives.Count);
        var used = lessons.SelectMany(lesson => lesson.Objectives).SelectMany(o => o.KeyPointNumbers).ToHashSet();
        var usedKeyPoints = keyPoints.Where(point => used.Contains(point.Number)).ToList();
        var quiz = await _chat.AskAsync<QuizAnswer>(
            Prompts.WriteQuiz,
            $"""
            {ToText(request)}

            Write {Math.Max(MinimumQuizQuestions, objectiveCount)} questions.

            {TrainingText.Write(usedKeyPoints)}

            Lessons:
            {StructuredChat.ToJson(lessons)}
            """,
            cancellationToken);
        var training = new Training(plan.Title, keyPoints, lessons, quiz.Questions);

        report("5/5 Checking the training against the document...");
        var review = await _chat.AskAsync<ReviewAnswer>(
            Prompts.Review,
            $"{TrainingText.Write(usedKeyPoints)}\n\nTraining:\n{StructuredChat.ToJson(new { lessons, fullQuiz = quiz.Questions })}",
            cancellationToken);

        report($"Done. {_chat.Usage}");
        return new TrainingDraft(
            training,
            plan.LeftOut,
            rejected,
            TrainingCheck.FindProblems(training),
            [.. review.Problems.Select(problem => $"{problem.Where}: {problem.Problem}")]);
    }

    private async Task<Lesson> WriteLessonAsync(
        Lesson lesson,
        IReadOnlyList<Lesson> plan,
        IReadOnlyList<KeyPoint> keyPoints,
        TrainingRequest request,
        CancellationToken cancellationToken)
    {
        var used = lesson.Objectives.SelectMany(objective => objective.KeyPointNumbers).ToHashSet();
        var written = await _chat.AskAsync<LessonAnswer>(
            Prompts.WriteLesson,
            $"""
            {ToText(request)}

            All lessons, in order: {string.Join("; ", plan.Select(item => item.Title))}
            Write this lesson: {lesson.Title}

            Objectives:
            {StructuredChat.ToJson(lesson.Objectives)}

            {TrainingText.Write(keyPoints.Where(point => used.Contains(point.Number)))}
            """,
            cancellationToken);
        return lesson with { Text = written.Text, PracticeQuestions = written.PracticeQuestions };
    }

    private static (List<KeyPoint> KeyPoints, List<string> Rejected) CheckQuotes(
        IReadOnlyList<FoundKeyPoint> found, QuoteCheck check)
    {
        var keyPoints = new List<KeyPoint>();
        var rejected = new List<string>();
        foreach (var point in found)
        {
            if (check.FindPage(point.Quote) is { } page)
            {
                keyPoints.Add(new KeyPoint(keyPoints.Count + 1, point.Statement, point.Quote, page));
            }
            else
            {
                rejected.Add($"{point.Statement} (quote: \"{point.Quote}\")");
            }
        }

        return (keyPoints, rejected);
    }

    private static List<Lesson> NumberObjectives(PlanAnswer plan)
    {
        var number = 0;
        return [.. plan.Lessons.Select(lesson => new Lesson(
            lesson.Title,
            [.. lesson.Objectives.Select(o => new Objective(++number, o.EmployeeCan, o.KeyPointNumbers))],
            Text: "",
            PracticeQuestions: []))];
    }

    private static string ToText(TrainingRequest request) =>
        $"Training request:\nFor: {request.Audience}\nGoal: {request.Goal}";
}
