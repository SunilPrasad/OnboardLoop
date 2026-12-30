namespace App.Domain.Trainings;

/// <summary>Lessons with their practice questions, and one full quiz.</summary>
public sealed record Training(
    string Title, IReadOnlyList<KeyPoint> KeyPoints, IReadOnlyList<Lesson> Lessons, IReadOnlyList<Question> FullQuiz);

/// <summary>A short text to read, followed by practice questions.</summary>
public sealed record Lesson(
    string Title, IReadOnlyList<Objective> Objectives, string Text, IReadOnlyList<Question> PracticeQuestions);

/// <summary>What an employee can do after a lesson, and the key points it is based on.</summary>
public sealed record Objective(int Number, string EmployeeCan, IReadOnlyList<int> KeyPointNumbers);

/// <summary>
/// A question about a situation at work. The correct answer is kept apart from the wrong ones, so there is
/// always exactly one.
/// </summary>
public sealed record Question(
    int ObjectiveNumber,
    IReadOnlyList<int> KeyPointNumbers,
    string Text,
    Answer CorrectAnswer,
    IReadOnlyList<Answer> WrongAnswers);

/// <summary>An answer, and what the employee is told after choosing it.</summary>
public sealed record Answer(string Text, string Feedback);
