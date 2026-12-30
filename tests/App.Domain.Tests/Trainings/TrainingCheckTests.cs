using App.Domain.Trainings;

namespace App.Domain.Tests.Trainings;

public sealed class TrainingCheckTests
{
    private static readonly Training _good = new(
        "Security",
        [new KeyPoint(1, "Report lost devices.", "quote", 1), new KeyPoint(2, "Lock your screen.", "quote", 2)],
        [
            new Lesson("Devices", [new Objective(1, "report a lost device", [1])], "Text", [Question(1, 1)]),
            new Lesson("Desk", [new Objective(2, "lock the screen", [2])], "Text", [Question(2, 2)]),
        ],
        [Question(1, 1), Question(2, 2)]);

    [Fact, Trait("AC", "AC-TRN-001.4")]
    public void Complete_training_has_no_problems() => TrainingCheck.FindProblems(_good).Should().BeEmpty();

    [Fact, Trait("AC", "AC-TRN-001.4")]
    public void Objective_missing_from_the_full_quiz_is_reported() =>
        ProblemsWith(_good with { FullQuiz = [Question(1, 1)] }).Should().Be("Objective 2 is not tested in the full quiz.");

    [Fact, Trait("AC", "AC-TRN-001.4")]
    public void Objective_without_a_practice_question_is_reported() =>
        ProblemsWith(_good with { Lessons = [_good.Lessons[0], _good.Lessons[1] with { PracticeQuestions = [] }] })
            .Should().Be("Objective 2 has no practice question in its lesson.");

    [Fact, Trait("AC", "AC-TRN-001.4")]
    public void Question_about_something_not_taught_is_reported() =>
        ProblemsWith(_good with { FullQuiz = [.. _good.FullQuiz, Question(9, 1)] }).Should().Contain("not taught");

    [Fact, Trait("AC", "AC-TRN-001.4")]
    public void Question_using_key_points_of_another_objective_is_reported() =>
        ProblemsWith(_good with { FullQuiz = [.. _good.FullQuiz, Question(1, 2)] }).Should().Contain("does not cover");

    [Fact, Trait("AC", "AC-TRN-001.4")]
    public void Question_with_one_wrong_answer_is_reported() =>
        ProblemsWith(_good with { FullQuiz = [.. _good.FullQuiz, Question(1, 1) with { WrongAnswers = [new Answer("No", "No.")] }] })
            .Should().Contain("fewer than two wrong answers");

    [Fact, Trait("AC", "AC-TRN-001.4")]
    public void Objective_based_on_an_unknown_key_point_is_reported() =>
        ProblemsWith(_good with { KeyPoints = [_good.KeyPoints[0]] }).Should().Contain("not based on key points");

    private static string ProblemsWith(Training training) => TrainingCheck.FindProblems(training).Should().ContainSingle().Subject;

    private static Question Question(int objective, int keyPoint) => new(
        objective, [keyPoint], "What now?", new Answer("Yes", "Yes."), [new Answer("No", "No."), new Answer("Later", "No.")]);
}
