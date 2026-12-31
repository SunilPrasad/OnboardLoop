using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using App.Domain.Trainings;
using App.Infrastructure.Ai;
using App.Infrastructure.Documents;
using App.Infrastructure.Trainings;
using TrainingMaker;

// An experiment: turns one PDF into a complete training, written to a file for a person to judge.
Console.OutputEncoding = Encoding.UTF8;
var json = new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

if (int.TryParse(OptionValue("--storyboard"), out var lessonNumber))
{
    return await WriteStoryboardAsync(args[0], lessonNumber);
}

var audience = OptionValue("--for");
var goal = OptionValue("--goal");
var apiKey = Environment.GetEnvironmentVariable("OPENROUTER_API_KEY");
if (args.Length == 0 || !File.Exists(args[0]) || audience is null || goal is null || string.IsNullOrWhiteSpace(apiKey))
{
    Console.WriteLine($"""
        Turns a PDF into a training: a plan, lessons with practice questions and a full quiz.
        The file is sent to an AI model through OpenRouter, so set the environment variable OPENROUTER_API_KEY.

        dotnet run --project tools/TrainingMaker -- <file.pdf> --for "who it is for" --goal "what they should do"

          --model name   another OpenRouter model (default: {OpenRouter.WritingModel})

        The training is saved next to the PDF: .training.md to read, and .training.json for the next step.

        dotnet run --project tools/TrainingMaker -- <file.training.json> --storyboard 3

          writes the storyboard of an animated lesson, here for lesson 3
        """);
    return 1;
}

var pdf = await File.ReadAllBytesAsync(args[0]);
using var stream = new MemoryStream(pdf);
var document = PdfDocumentReader.Read(stream);
if (document.Count == 0)
{
    Console.WriteLine("No text was found. The PDF may be a scan, which is not supported yet.");
    return 1;
}

var model = OptionValue("--model") ?? OpenRouter.WritingModel;
using var chat = OpenRouter.CreateChatClient(apiKey, model);
var writer = new TrainingWriter(chat, Console.WriteLine);
var draft = await writer.WriteAsync(
    pdf, new QuoteCheck(document), new TrainingRequest(audience, goal), CancellationToken.None);

var output = Path.ChangeExtension(args[0], ".training.md");
await File.WriteAllTextAsync(output, TrainingPage.Write(draft, Path.GetFileName(args[0]), model));
await File.WriteAllTextAsync(Path.ChangeExtension(args[0], ".training.json"), JsonSerializer.Serialize(draft.Training, json));
Console.WriteLine($"Saved {Path.GetFullPath(output)}");
return 0;

async Task<int> WriteStoryboardAsync(string path, int number)
{
    var training = File.Exists(path) ? JsonSerializer.Deserialize<Training>(await File.ReadAllTextAsync(path), json) : null;
    var key = Environment.GetEnvironmentVariable("OPENROUTER_API_KEY");
    if (training is null || number < 1 || number > training.Lessons.Count || string.IsNullOrWhiteSpace(key))
    {
        Console.WriteLine("Give a .training.json file and the number of one of its lessons, and set OPENROUTER_API_KEY.");
        return 1;
    }

    var writingModel = OptionValue("--model") ?? OpenRouter.WritingModel;
    using var client = OpenRouter.CreateChatClient(key, writingModel);
    var storyboard = await new StoryboardWriter(client, Console.WriteLine)
        .WriteAsync(training, training.Lessons[number - 1], CancellationToken.None);

    var target = path.Replace(".training.json", $".lesson-{number}.storyboard", StringComparison.Ordinal);
    await File.WriteAllTextAsync(target + ".json", JsonSerializer.Serialize(storyboard.Storyboard, json));
    await File.WriteAllTextAsync(target + ".md", StoryboardPage.Write(storyboard, writingModel));
    Console.WriteLine($"Saved {Path.GetFullPath(target)}.md");
    return 0;
}

string? OptionValue(string name)
{
    var index = Array.IndexOf(args, name);
    return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
}
