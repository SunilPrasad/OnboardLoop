using App.Domain.Trainings;

namespace App.Domain.Tests.Trainings;

public sealed class StoryboardCheckTests
{
    private static readonly Lesson _lesson = new("Allergies", [new Objective(1, "write down an allergy", [4])], "Text", []);

    private static readonly Scene _picture = new(
        SceneKind.Picture, "Marco hears about an allergy.", "Marco at the pass", ["Marco"],
        [new Label("Write it down", LabelKind.Do, "an allergy")], Message: null, Speech: null, Question: null);

    private static readonly Scene _message = _picture with
    {
        Kind = SceneKind.Message,
        Labels = [],
        Message = new Message("Order 27", ["Walnut cake", "No nuts!"], [new Highlight("No nuts", "Allergy", "hears about")]),
    };

    private static readonly Scene _question = _picture with
    {
        Kind = SceneKind.Question,
        Labels = [],
        Question = new Question(
            1, [4], "What now?", new Answer("Write it", "Yes."), [new Answer("Wait", "No."), new Answer("Guess", "No.")]),
    };

    private static readonly Storyboard _good = new(
        "Marco", [new Character("Marco", "Green apron")],
        [_picture, _message, _picture, _question, _picture with { Kind = SceneKind.Speech, Speech = "I am allergic to nuts." }, _picture, _picture]);

    [Fact, Trait("AC", "AC-TRN-002.2")]
    public void Complete_storyboard_has_no_problems() => StoryboardCheck.FindProblems(_good, _lesson).Should().BeEmpty();

    [Fact, Trait("AC", "AC-TRN-002.2")]
    public void Label_that_waits_for_words_the_voice_never_says_is_reported() =>
        ProblemWith(_picture with { Labels = [new Label("Stop", LabelKind.Plain, "stop now")] }).Should().Contain("never says");

    [Fact, Trait("AC", "AC-TRN-002.2")]
    public void Highlight_that_is_not_in_the_message_is_reported() =>
        ProblemWith(_message with { Message = _message.Message! with { Highlights = [new Highlight("Milk", "Allergy", "hears")] } })
            .Should().Contain("does not contain");

    [Fact, Trait("AC", "AC-TRN-002.2")]
    public void Unknown_person_is_reported() =>
        ProblemWith(_picture with { People = ["Stranger"] }).Should().Contain("not in the list of characters");

    [Fact, Trait("AC", "AC-TRN-002.2")]
    public void Long_voice_is_reported() =>
        ProblemWith(_picture with { Voice = "an allergy " + string.Join(' ', Enumerable.Repeat("word", 40)) }).Should().Contain("1 to 35 words");

    [Fact, Trait("AC", "AC-TRN-002.2")]
    public void Second_question_is_reported() => ProblemWith(_question).Should().Contain("exactly one question");

    [Fact, Trait("AC", "AC-TRN-002.2")]
    public void Scene_without_the_part_its_kind_needs_is_reported() =>
        ProblemWith(_message with { Message = null }).Should().Contain("only a message scene has a message");

    [Fact, Trait("AC", "AC-TRN-002.2")]
    public void Question_about_another_lesson_is_reported() =>
        StoryboardCheck.FindProblems(_good, _lesson with { Objectives = [new Objective(1, "x", [5])] })
            .Should().ContainSingle().Which.Should().Contain("not based on this lesson");

    // Replaces an ordinary scene in the middle of a good story.
    private static string ProblemWith(Scene scene) =>
        StoryboardCheck.FindProblems(_good with { Scenes = [.. _good.Scenes.Select((s, i) => i == 2 ? scene : s)] }, _lesson)
            .Should().ContainSingle().Subject;
}
