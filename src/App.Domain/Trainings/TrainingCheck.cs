namespace App.Domain.Trainings;

/// <summary>Finds gaps in a training that need no AI to see (REQ-TRN-001).</summary>
public static class TrainingCheck
{
    public static IReadOnlyList<string> FindProblems(Training training)
    {
        var problems = new List<string>();
        var known = training.KeyPoints.Select(point => point.Number).ToHashSet();
        var objectives = training.Lessons.SelectMany(lesson => lesson.Objectives).ToList();

        foreach (var lesson in training.Lessons)
        {
            foreach (var objective in lesson.Objectives)
            {
                if (objective.KeyPointNumbers.Count == 0 || !objective.KeyPointNumbers.All(known.Contains))
                {
                    problems.Add($"Objective {objective.Number} is not based on key points from the document.");
                }

                if (lesson.PracticeQuestions.All(question => question.ObjectiveNumber != objective.Number))
                {
                    problems.Add($"Objective {objective.Number} has no practice question in its lesson.");
                }

                if (training.FullQuiz.All(question => question.ObjectiveNumber != objective.Number))
                {
                    problems.Add($"Objective {objective.Number} is not tested in the full quiz.");
                }
            }

            CheckQuestions(lesson.PracticeQuestions, $"Practice question in \"{lesson.Title}\"", lesson.Objectives);
        }

        CheckQuestions(training.FullQuiz, "Full quiz question", objectives);
        return problems;

        void CheckQuestions(IReadOnlyList<Question> questions, string kind, IReadOnlyList<Objective> taught)
        {
            foreach (var question in questions)
            {
                var objective = taught.FirstOrDefault(item => item.Number == question.ObjectiveNumber);
                if (objective is null)
                {
                    problems.Add($"{kind} tests something that is not taught: {question.Text}");
                }
                else if (question.KeyPointNumbers.Count == 0
                    || !question.KeyPointNumbers.All(number => objective.KeyPointNumbers.Contains(number)))
                {
                    problems.Add($"{kind} uses key points that its objective does not cover: {question.Text}");
                }

                if (question.WrongAnswers.Count < 2)
                {
                    problems.Add($"{kind} has fewer than two wrong answers: {question.Text}");
                }
            }
        }
    }
}
