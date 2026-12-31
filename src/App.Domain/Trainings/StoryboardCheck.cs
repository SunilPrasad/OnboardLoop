using App.Domain.Documents;

namespace App.Domain.Trainings;

/// <summary>Finds mistakes in a storyboard before money is spent on pictures and voice (REQ-TRN-002).</summary>
public static class StoryboardCheck
{
    public const int MinimumScenes = 7;
    public const int MaximumScenes = 11;
    public const int MaximumWordsPerScene = 35;
    public const int MaximumWords = 200;
    public const int MaximumLabelWords = 6;

    public static IReadOnlyList<string> FindProblems(Storyboard storyboard, Lesson lesson)
    {
        var problems = new List<string>();
        var scenes = storyboard.Scenes;
        var names = storyboard.Characters.Select(character => character.Name).ToHashSet();
        var keyPoints = lesson.Objectives.SelectMany(objective => objective.KeyPointNumbers).ToHashSet();

        Require(scenes.Count is >= MinimumScenes and <= MaximumScenes,
            $"The story has {scenes.Count} scenes instead of {MinimumScenes} to {MaximumScenes}.");
        var words = scenes.Sum(scene => Chunker.CountWords(scene.Voice));
        Require(words <= MaximumWords, $"The narrator says {words} words, more than {MaximumWords}.");
        Require(scenes.Count(scene => scene.Kind == SceneKind.Question) == 1, "The story must have exactly one question.");
        Require(scenes.Count > 0 && scenes[0].Kind != SceneKind.Question && scenes[^1].Kind != SceneKind.Question,
            "The question must come in the middle of the story.");

        for (var i = 0; i < scenes.Count; i++)
        {
            var scene = scenes[i];
            var where = $"Scene {i + 1}";
            Require(Chunker.CountWords(scene.Voice) is > 0 and <= MaximumWordsPerScene,
                $"{where}: the voice must have 1 to {MaximumWordsPerScene} words.");
            Require(scene.People.All(names.Contains), $"{where}: a person in the picture is not in the list of characters.");
            Require((scene.Message is not null) == (scene.Kind == SceneKind.Message), $"{where}: only a message scene has a message.");
            Require(!string.IsNullOrEmpty(scene.Speech) == (scene.Kind == SceneKind.Speech), $"{where}: only a speech scene has speech.");
            Require((scene.Question is not null) == (scene.Kind == SceneKind.Question), $"{where}: only a question scene has a question.");

            foreach (var label in scene.Labels)
            {
                Require(Chunker.CountWords(label.Text) <= MaximumLabelWords, $"{where}: the label \"{label.Text}\" is too long.");
                Require(IsSpoken(label.AppearsAt, scene), $"{where}: the voice never says \"{label.AppearsAt}\".");
            }

            foreach (var highlight in scene.Message?.Highlights ?? [])
            {
                Require(scene.Message!.Lines.Append(scene.Message.Header).Any(line => line.Contains(highlight.Words, StringComparison.Ordinal)),
                    $"{where}: the message does not contain \"{highlight.Words}\".");
                Require(IsSpoken(highlight.AppearsAt, scene), $"{where}: the voice never says \"{highlight.AppearsAt}\".");
            }

            if (scene.Question is { } question)
            {
                Require(question.WrongAnswers.Count >= 2, $"{where}: the question has fewer than two wrong answers.");
                Require(question.KeyPointNumbers.Count > 0 && question.KeyPointNumbers.All(keyPoints.Contains),
                    $"{where}: the question is not based on this lesson's key points.");
            }
        }

        return problems;

        void Require(bool isRight, string problem)
        {
            if (!isRight)
            {
                problems.Add(problem);
            }
        }
    }

    private static bool IsSpoken(string words, Scene scene) =>
        words.Length > 0 && scene.Voice.Contains(words, StringComparison.OrdinalIgnoreCase);
}
