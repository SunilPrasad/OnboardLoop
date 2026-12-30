using System.Text;
using App.Domain.Trainings;
using App.Infrastructure.Ai;
using App.Infrastructure.Documents;
using App.Infrastructure.Trainings;
using TrainingMaker;

// An experiment: turns one PDF into a complete training, written to a file for a person to judge.
Console.OutputEncoding = Encoding.UTF8;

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

        The training is saved next to the PDF, with the ending .training.md.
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
Console.WriteLine($"Saved {Path.GetFullPath(output)}");
return 0;

string? OptionValue(string name)
{
    var index = Array.IndexOf(args, name);
    return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
}
