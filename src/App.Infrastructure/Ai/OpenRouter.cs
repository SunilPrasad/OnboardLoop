using System.ClientModel;
using Microsoft.Extensions.AI;
using OpenAI;

namespace App.Infrastructure.Ai;

/// <summary>Connects to AI models through OpenRouter, which accepts the same requests as OpenAI.</summary>
public static class OpenRouter
{
    public const string EmbeddingModel = "openai/text-embedding-3-small";

    public const string WritingModel = "anthropic/claude-sonnet-5.6";

    private static readonly OpenAIClientOptions _options = new()
    {
        Endpoint = new Uri("https://openrouter.ai/api/v1"),

        // Writing a long answer can take minutes.
        NetworkTimeout = TimeSpan.FromMinutes(10),
    };

    public static IEmbeddingGenerator<string, Embedding<float>> CreateEmbeddingGenerator(string apiKey) =>
        CreateClient(apiKey).GetEmbeddingClient(EmbeddingModel).AsIEmbeddingGenerator();

    public static IChatClient CreateChatClient(string apiKey, string model) =>
        CreateClient(apiKey).GetChatClient(model).AsIChatClient();

    private static OpenAIClient CreateClient(string apiKey) => new(new ApiKeyCredential(apiKey), _options);
}
