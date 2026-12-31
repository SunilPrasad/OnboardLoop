using System.Text.Json;
using Microsoft.Extensions.AI;

namespace App.Infrastructure.Ai;

/// <summary>Asks an AI model for an answer in a fixed shape, and counts the tokens used.</summary>
internal sealed class StructuredChat(IChatClient chat)
{
    private static readonly JsonSerializerOptions _json = new(AIJsonUtilities.DefaultOptions);

    private long _inputTokens;
    private long _outputTokens;

    public string Usage => $"The AI read {_inputTokens:N0} tokens and wrote {_outputTokens:N0}.";

    public static string ToJson(object value) => JsonSerializer.Serialize(value, _json);

    public Task<T> AskAsync<T>(string instructions, string material, CancellationToken cancellationToken) =>
        AskAsync<T>(instructions, [new TextContent(material)], cancellationToken);

    public async Task<T> AskAsync<T>(string instructions, IList<AIContent> material, CancellationToken cancellationToken)
    {
        var options = new ChatOptions
        {
            // Structured output: the answer must be JSON in the shape of T.
            ResponseFormat = ChatResponseFormat.ForJsonSchema<T>(_json),
            MaxOutputTokens = 32_000,
        };
        var response = await chat.GetResponseAsync(
            [new ChatMessage(ChatRole.System, instructions), new ChatMessage(ChatRole.User, material)],
            options,
            cancellationToken);

        Interlocked.Add(ref _inputTokens, response.Usage?.InputTokenCount ?? 0);
        Interlocked.Add(ref _outputTokens, response.Usage?.OutputTokenCount ?? 0);
        if (response.FinishReason == ChatFinishReason.Length)
        {
            throw new InvalidOperationException("The AI's answer was too long and was cut off.");
        }

        return JsonSerializer.Deserialize<T>(response.Text, _json)
            ?? throw new InvalidOperationException("The AI gave an empty answer.");
    }
}
