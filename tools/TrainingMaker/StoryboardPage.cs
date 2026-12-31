using App.Domain.Trainings;
using App.Infrastructure.Trainings;

namespace TrainingMaker;

/// <summary>Writes a storyboard as one Markdown file for the creator to approve.</summary>
internal static class StoryboardPage
{
    public static string Write(StoryboardDraft draft, string model)
    {
        var storyboard = draft.Storyboard;
        var page = $"# {storyboard.Title}\n\nStoryboard made by AI ({model}). Approve it before pictures and voice are made.\n\n";
        page += List("Mistakes found by code", draft.Problems);
        page += List("Comments from the AI reviewer", draft.ReviewComments);
        page += List("Characters", storyboard.Characters.Select(character => $"**{character.Name}:** {character.Look}"));

        for (var i = 0; i < storyboard.Scenes.Count; i++)
        {
            page += Write(storyboard.Scenes[i], i + 1);
        }

        return page;
    }

    private static string Write(Scene scene, int number)
    {
        var text = $"## {number}. {scene.Kind}\n\n🔊 \"{scene.Voice}\"\n\n🖼 {scene.Picture}\n\n";
        foreach (var label in scene.Labels)
        {
            var mark = label.Kind switch { LabelKind.Do => "✓ ", LabelKind.DoNot => "✕ ", _ => "" };
            text += $"- **{mark}{label.Text}** when the voice says \"{label.AppearsAt}\"\n";
        }

        if (scene.Speech is not null)
        {
            text += $"💬 \"{scene.Speech}\"\n";
        }

        if (scene.Message is { } message)
        {
            text += $"> {message.Header}\n>\n> {string.Join("\n>\n> ", message.Lines)}\n\n";
            text += string.Concat(message.Highlights.Select(h => $"- **{h.Words}** → {h.Note}, when the voice says \"{h.AppearsAt}\"\n"));
        }

        if (scene.Question is { } question)
        {
            text += $"**{question.Text}**\n\n- ✅ {question.CorrectAnswer.Text} *{question.CorrectAnswer.Feedback}*\n";
            text += string.Concat(question.WrongAnswers.Select(answer => $"- ❌ {answer.Text} *{answer.Feedback}*\n"));
        }

        return text + '\n';
    }

    private static string List(string title, IEnumerable<string> items) =>
        $"**{title}**\n\n{string.Join('\n', items.Select(item => $"- {item}").DefaultIfEmpty("- None"))}\n\n";
}
