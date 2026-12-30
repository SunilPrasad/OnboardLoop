using System.ComponentModel;
using App.Domain.Trainings;

namespace App.Infrastructure.Trainings;

// The fixed formats the AI must answer in. The descriptions are sent to the AI with the format.

internal sealed record KeyPointsAnswer(IReadOnlyList<FoundKeyPoint> KeyPoints);

internal sealed record FoundKeyPoint(
    [property: Description("The point in one plain sentence")] string Statement,
    [property: Description("The shortest complete passage that says it, copied word for word")] string Quote);

internal sealed record PlanAnswer(
    [property: Description("A short title for the training")] string Title,
    IReadOnlyList<PlannedLesson> Lessons,
    [property: Description("Every key point that no objective uses, with the reason")] IReadOnlyList<LeftOutKeyPoint> LeftOut);

internal sealed record PlannedLesson(string Title, IReadOnlyList<PlannedObjective> Objectives);

internal sealed record PlannedObjective(
    [property: Description("Completes 'After this lesson, the employee can...' with an action that can be seen")] string EmployeeCan,
    IReadOnlyList<int> KeyPointNumbers);

internal sealed record LessonAnswer(
    [property: Description("The lesson in Markdown, without the title and without the questions")] string Text,
    IReadOnlyList<Question> PracticeQuestions);

internal sealed record QuizAnswer(IReadOnlyList<Question> Questions);

internal sealed record ReviewAnswer(
    [property: Description("Only real problems. Empty when there are none.")] IReadOnlyList<ReviewProblem> Problems);

internal sealed record ReviewProblem(
    [property: Description("The lesson title, or the first words of the question")] string Where, string Problem);
