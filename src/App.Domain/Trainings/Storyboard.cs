using System.ComponentModel;
using System.Text.Json.Serialization;

namespace App.Domain.Trainings;

/// <summary>The script of an animated lesson: what is seen, heard and asked, scene by scene.</summary>
public sealed record Storyboard(
    string Title,
    [property: Description("Everyone who appears in a picture")] IReadOnlyList<Character> Characters,
    IReadOnlyList<Scene> Scenes);

/// <summary>A person in the story. The same look is used for every picture.</summary>
public sealed record Character(
    string Name,
    [property: Description("Age, hair, clothes and one thing that is easy to recognise. The same in the whole story.")] string Look);

/// <summary>One step of the story. Which parts are filled in depends on the kind.</summary>
public sealed record Scene(
    SceneKind Kind,
    [property: Description("What the narrator says. For a question, the question itself.")] string Voice,
    [property: Description("What the drawing shows: people by name, place, action and mood. No text in the drawing.")] string Picture,
    [property: Description("Names of the characters in the picture")] IReadOnlyList<string> People,
    [property: Description("Short words shown on the picture. Empty for a message or a question.")] IReadOnlyList<Label> Labels,
    [property: Description("Only for a message, otherwise null")] Message? Message,
    [property: Description("Only for speech, otherwise null. What the person in the picture says, at most 12 words.")] string? Speech,
    [property: Description("Only for a question, otherwise null")] Question? Question);

[JsonConverter(typeof(JsonStringEnumConverter<SceneKind>))]
public enum SceneKind
{
    /// <summary>A picture with labels.</summary>
    Picture,

    /// <summary>An email, note, sign or form, drawn by code so its words are always exact.</summary>
    Message,

    /// <summary>A person says something in a speech bubble.</summary>
    Speech,

    /// <summary>The story stops until the employee answers.</summary>
    Question,
}

/// <summary>Words on the picture that appear while the narrator speaks.</summary>
public sealed record Label(
    [property: Description("At most 6 words")] string Text,
    LabelKind Kind,
    [property: Description("Words copied exactly from this scene's voice. The label appears when they are spoken.")] string AppearsAt);

[JsonConverter(typeof(JsonStringEnumConverter<LabelKind>))]
public enum LabelKind
{
    Plain,
    Do,
    DoNot,
}

/// <summary>A written message, shown on screen.</summary>
public sealed record Message(
    [property: Description("Such as 'From: Anna Keller <anna@example.com>' or 'Order 27'")] string Header,
    IReadOnlyList<string> Lines,
    [property: Description("Parts to point out. Empty when the employee should look for themselves first.")] IReadOnlyList<Highlight> Highlights);

public sealed record Highlight(
    [property: Description("Words copied exactly from the header or a line")] string Words,
    [property: Description("Why they matter, 1 to 3 words")] string Note,
    [property: Description("Words copied exactly from this scene's voice")] string AppearsAt);
