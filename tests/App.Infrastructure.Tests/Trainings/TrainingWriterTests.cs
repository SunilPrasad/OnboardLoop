using App.Domain.Documents;
using App.Domain.Trainings;
using App.Infrastructure.Trainings;
using Microsoft.Extensions.AI;

namespace App.Infrastructure.Tests.Trainings;

public sealed class TrainingWriterTests
{
    private const string Question = """
        {"objectiveNumber":1,"keyPointNumbers":[1],"text":"What now?",
         "correctAnswer":{"text":"Report it","feedback":"Yes."},
         "wrongAnswers":[{"text":"Wait","feedback":"No."},{"text":"Search","feedback":"No."}]}
        """;

    private static readonly QuoteCheck _document = new([new Paragraph("Report a lost device within one hour.", 3)]);

    [Fact, Trait("AC", "AC-TRN-001.1"), Trait("AC", "AC-TRN-001.2"), Trait("AC", "AC-TRN-001.3")]
    public async Task Pdf_becomes_a_training_and_an_invented_rule_is_left_out()
    {
        using var chat = new FakeChat(
            """
            {"keyPoints":[
              {"statement":"Give the finder a reward.","quote":"Always give the finder a reward."},
              {"statement":"Report a lost device within one hour.","quote":"Report a lost device within one hour."}]}
            """,
            """
            {"title":"Devices","leftOut":[],
             "lessons":[{"title":"Lost devices","objectives":[{"employeeCan":"report a lost device","keyPointNumbers":[1]}]}]}
            """,
            $$"""{"text":"The lesson.","practiceQuestions":[{{Question}}]}""",
            $$"""{"questions":[{{Question}}]}""",
            """{"problems":[{"where":"Lost devices","problem":"Too strict."}]}""");

        var draft = await new TrainingWriter(chat, _ => { }).WriteAsync(
            new byte[] { 1, 2, 3 }, _document, new TrainingRequest("Everyone", "Stay safe"), CancellationToken.None);

        chat.Requests[0].SelectMany(message => message.Contents).OfType<DataContent>()
            .Should().ContainSingle().Which.MediaType.Should().Be("application/pdf");
        chat.Requests.Skip(1).SelectMany(messages => messages).Should().NotContain(message => message.Text.Contains("reward"));
        draft.RejectedQuotes.Should().ContainSingle().Which.Should().Contain("reward");
        draft.Training.KeyPoints.Should().Equal(
            new KeyPoint(1, "Report a lost device within one hour.", "Report a lost device within one hour.", 3));
        draft.Training.Lessons.Should().ContainSingle().Which.Text.Should().Be("The lesson.");
        draft.Training.FullQuiz.Should().ContainSingle().Which.CorrectAnswer.Text.Should().Be("Report it");
        draft.Problems.Should().BeEmpty();
        draft.ReviewComments.Should().Equal("Lost devices: Too strict.");
    }

    /// <summary>Stands in for the AI model: gives the prepared answers in order.</summary>
    private sealed class FakeChat(params string[] answers) : IChatClient
    {
        public List<List<ChatMessage>> Requests { get; } = [];

        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
        {
            Requests.Add([.. messages]);
            return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, answers[Requests.Count - 1])));
        }

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }
}
