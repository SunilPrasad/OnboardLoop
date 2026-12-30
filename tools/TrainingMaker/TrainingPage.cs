using System.Text;
using App.Domain.Trainings;
using App.Infrastructure.Trainings;

namespace TrainingMaker;

/// <summary>Writes a training as one Markdown file: first what the creator checks, then what the employee sees.</summary>
internal static class TrainingPage
{
    public static string Write(TrainingDraft draft, string source, string model)
    {
        var training = draft.Training;
        var page = new StringBuilder();
        AddLine(page, $"""
            # {training.Title}

            Draft made by AI ({model}) from `{source}`. A person must review it before employees see it.

            ## Lesson plan

            | Lesson | After it, the employee can... | From pages |
            | --- | --- | --- |
            """);
        foreach (var (lesson, index) in training.Lessons.Select((lesson, index) => (lesson, index)))
        {
            var goals = string.Join("<br>", lesson.Objectives.Select(o => $"{o.Number}. {o.EmployeeCan}"));
            AddLine(page, $"| {index + 1}. {lesson.Title} | {goals} | {Pages(training, lesson.Objectives.SelectMany(o => o.KeyPointNumbers))} |");
        }

        AddLine(page, "\n## To check before publishing\n");
        AppendList(page, "Found by code", draft.Problems);
        AppendList(page, "Found by the AI reviewer", draft.ReviewComments);
        AppendList(page, "Not used, because the quote is not in the document", draft.RejectedQuotes);
        AppendList(page, "Left out of the training", draft.LeftOut.Select(item =>
            $"{training.KeyPoints.FirstOrDefault(p => p.Number == item.KeyPointNumber)?.Statement ?? $"Key point {item.KeyPointNumber}"} *{item.Reason}*"));

        foreach (var (lesson, index) in training.Lessons.Select((lesson, index) => (lesson, index)))
        {
            AddLine(page, $"---\n\n## Lesson {index + 1}: {lesson.Title}\n\n{lesson.Text}\n\n### Practice\n");
            AppendQuestions(page, training, lesson.PracticeQuestions);
        }

        AddLine(page, $"---\n\n## Full quiz\n\n{training.FullQuiz.Count} questions. 80% to pass.\n");
        AppendQuestions(page, training, training.FullQuiz);

        AddLine(page, "---\n\n## Key points and where they come from\n");
        foreach (var point in training.KeyPoints)
        {
            AddLine(page, $"{point.Number}. {point.Statement}  \n   Page {point.PageNumber}: \"{point.Quote.ReplaceLineEndings(" ")}\"");
        }

        return page.ToString();
    }

    private static void AppendList(StringBuilder page, string title, IEnumerable<string> items)
    {
        var lines = items.Select(item => $"- {item}").DefaultIfEmpty("- None");
        AddLine(page, $"**{title}**\n\n{string.Join('\n', lines)}\n");
    }

    private static void AppendQuestions(StringBuilder page, Training training, IReadOnlyList<Question> questions)
    {
        for (var i = 0; i < questions.Count; i++)
        {
            var question = questions[i];
            var answers = question.WrongAnswers.ToList();

            // Spreads the correct answer over A, B, C and D. The app will mix the order for each attempt.
            answers.Insert((i * 3 + 1) % (answers.Count + 1), question.CorrectAnswer);

            AddLine(page, $"**{i + 1}. {question.Text}**\n");
            AddLine(page, string.Join('\n', answers.Select((answer, n) => $"- {Letter(n)}. {answer.Text}")));
            AddLine(page, "\n<details><summary>Answer and feedback</summary>\n");
            AddLine(page, string.Join('\n', answers.Select((answer, n) =>
                $"- {(answer == question.CorrectAnswer ? "✅" : "❌")} **{Letter(n)}.** {answer.Feedback}")));
            AddLine(page, $"\nSource: page {Pages(training, question.KeyPointNumbers)}. Tests objective {question.ObjectiveNumber}.\n\n</details>\n");
        }
    }

    private static void AddLine(StringBuilder page, string text) => page.Append(text).Append('\n');

    private static char Letter(int index) => (char)('A' + index);

    private static string Pages(Training training, IEnumerable<int> keyPointNumbers) =>
        string.Join(", ", training.KeyPoints
            .Where(point => keyPointNumbers.Contains(point.Number)).Select(point => point.PageNumber).Distinct().Order());
}
