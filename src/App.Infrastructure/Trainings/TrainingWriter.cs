using System.Text.Json;
using App.Domain.Trainings;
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

    private static readonly JsonSerializerOptions _json = new(AIJsonUtilities.DefaultOptions);

    private long _inputTokens;
    private long _outputTokens;

    public async Task<TrainingDraft> WriteAsync(
        ReadOnlyMemory<byte> pdf, QuoteCheck quoteCheck, TrainingRequest request, CancellationToken cancellationToken)
    {
        report("1/5 Reading the document and listing its key points...");
        var found = await AskAsync<KeyPointsAnswer>(
            Prompts.FindKeyPoints,
            [new DataContent(pdf, "application/pdf") { Name = "document.pdf" }, new TextContent("List the key points of this document.")],
            cancellationToken);
        var (keyPoints, rejected) = CheckQuotes(found.KeyPoints, quoteCheck);

        report($"2/5 Planning lessons from {keyPoints.Count} key points...");
        var plan = await AskAsync<PlanAnswer>(
            Prompts.Plan, $"{ToText(request)}\n\n{ToText(keyPoints)}", cancellationToken);
        var planned = NumberObjectives(plan);

        report($"3/5 Writing {planned.Count} lessons...");
        var lessons = await Task.WhenAll(planned.Select(
            lesson => WriteLessonAsync(lesson, planned, keyPoints, request, cancellationToken)));

        report("4/5 Writing the full quiz...");
        var objectiveCount = lessons.Sum(lesson => lesson.Objectives.Count);
        var used = lessons.SelectMany(lesson => lesson.Objectives).SelectMany(o => o.KeyPointNumbers).ToHashSet();
        var usedKeyPoints = keyPoints.Where(point => used.Contains(point.Number)).ToList();
        var quiz = await AskAsync<QuizAnswer>(
            Prompts.WriteQuiz,
            $"""
            {ToText(request)}

            Write {Math.Max(MinimumQuizQuestions, objectiveCount)} questions.

            {ToText(usedKeyPoints)}

            Lessons:
            {JsonSerializer.Serialize(lessons, _json)}
            """,
            cancellationToken);
        var training = new Training(plan.Title, keyPoints, lessons, quiz.Questions);

        report("5/5 Checking the training against the document...");
        var review = await AskAsync<ReviewAnswer>(
            Prompts.Review,
            $"{ToText(usedKeyPoints)}\n\nTraining:\n{JsonSerializer.Serialize(new { lessons, fullQuiz = quiz.Questions }, _json)}",
            cancellationToken);

        report($"Done. The AI read {_inputTokens:N0} tokens and wrote {_outputTokens:N0}.");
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
        var written = await AskAsync<LessonAnswer>(
            Prompts.WriteLesson,
            $"""
            {ToText(request)}

            All lessons, in order: {string.Join("; ", plan.Select(item => item.Title))}
            Write this lesson: {lesson.Title}

            Objectives:
            {JsonSerializer.Serialize(lesson.Objectives, _json)}

            {ToText(keyPoints.Where(point => used.Contains(point.Number)))}
            """,
            cancellationToken);
        return lesson with { Text = written.Text, PracticeQuestions = written.PracticeQuestions };
    }

    private Task<T> AskAsync<T>(string instructions, string material, CancellationToken cancellationToken) =>
        AskAsync<T>(instructions, [new TextContent(material)], cancellationToken);

    private async Task<T> AskAsync<T>(string instructions, IList<AIContent> material, CancellationToken cancellationToken)
    {
        var options = new ChatOptions
        {
            // Structured output: the answer must be JSON in the shape of T.
            ResponseFormat = ChatResponseFormat.ForJsonSchema<T>(_json),
            MaxOutputTokens = 32_000,
        };
        var response = await chat.GetResponseAsync(
            [new ChatMessage(ChatRole.System, instructions), new ChatMessage(ChatRole.User, material)],
            options,
            cancellationToken);

        Interlocked.Add(ref _inputTokens, response.Usage?.InputTokenCount ?? 0);
        Interlocked.Add(ref _outputTokens, response.Usage?.OutputTokenCount ?? 0);
        if (response.FinishReason == ChatFinishReason.Length)
        {
            throw new InvalidOperationException("The AI's answer was too long and was cut off.");
        }

        return JsonSerializer.Deserialize<T>(response.Text, _json)
            ?? throw new InvalidOperationException("The AI gave an empty answer.");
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

    private static string ToText(IEnumerable<KeyPoint> keyPoints) =>
        "Key points:\n" + string.Join('\n', keyPoints.Select(
            point => $"{point.Number}. {point.Statement} (document: \"{point.Quote}\")"));
}
