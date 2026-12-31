using System.Text.Json;
using App.Domain.Trainings;
using App.Infrastructure.Trainings;

namespace App.Infrastructure.Tests.Trainings;

public sealed class StoryboardWriterTests
{
    private const string Review = """{"problems":[{"where":"Scene 2","problem":"Too strict."}]}""";

    private static readonly Lesson _lesson = new("Allergies", [new Objective(1, "write down an allergy", [1])], "Text", []);

    private static readonly Training _training = new(
        "Food", [new KeyPoint(1, "Write it down.", "quote", 1), new KeyPoint(2, "Unrelated rule.", "quote", 1)], [_lesson], []);

    private static readonly Scene _picture = new(
        SceneKind.Picture, "Marco listens.", "Marco at the pass", ["Marco"], [], Message: null, Speech: null, Question: null);

    private static readonly Scene _question = _picture with
    {
        Kind = SceneKind.Question,
        Question = new Question(1, [1], "What now?", new Answer("Write", "Yes."), [new Answer("Wait", "No."), new Answer("Guess", "No.")]),
    };

    private static readonly Storyboard _good = new(
        "Marco", [new Character("Marco", "Green apron")], [_picture, _picture, _picture, _question, _picture, _picture, _picture]);

    private static readonly Storyboard _tooShort = _good with { Scenes = [_picture, _question, _picture] };

    [Fact, Trait("AC", "AC-TRN-002.1"), Trait("AC", "AC-TRN-002.4")]
    public async Task Good_storyboard_is_reviewed_and_returned()
    {
        using var chat = new FakeChat(Json(_good), Review);

        var draft = await WriteAsync(chat);

        draft.Storyboard.Should().BeEquivalentTo(_good);
        draft.Problems.Should().BeEmpty();
        draft.ReviewComments.Should().Equal("Scene 2: Too strict.");
        chat.Requests[0][1].Text.Should().Contain("Write it down.").And.NotContain("Unrelated rule.");
    }

    [Fact, Trait("AC", "AC-TRN-002.3")]
    public async Task Ai_gets_one_chance_to_correct_mistakes()
    {
        using var chat = new FakeChat(Json(_tooShort), Json(_good), Review);

        var draft = await WriteAsync(chat);

        chat.Requests[1][1].Text.Should().Contain("The story has 3 scenes");
        draft.Problems.Should().BeEmpty();
    }

    [Fact, Trait("AC", "AC-TRN-002.3")]
    public async Task Mistakes_that_are_left_are_shown_to_the_creator()
    {
        using var chat = new FakeChat(Json(_tooShort), Json(_tooShort), Review);

        var draft = await WriteAsync(chat);

        chat.Requests.Should().HaveCount(3);
        draft.Problems.Should().ContainSingle().Which.Should().Contain("The story has 3 scenes");
    }

    private static Task<StoryboardDraft> WriteAsync(FakeChat chat) =>
        new StoryboardWriter(chat, _ => { }).WriteAsync(_training, _lesson, CancellationToken.None);

    private static string Json(Storyboard storyboard) => JsonSerializer.Serialize(storyboard, JsonSerializerOptions.Web);
}
