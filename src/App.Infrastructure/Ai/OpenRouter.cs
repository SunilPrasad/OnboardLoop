using System.ClientModel;
using Microsoft.Extensions.AI;
using OpenAI;

namespace App.Infrastructure.Ai;

/// <summary>Connects to AI models through OpenRouter, which accepts the same requests as OpenAI.</summary>
public static class OpenRouter
{
    public const string EmbeddingModel = "openai/text-embedding-3-small";

    private static readonly Uri _endpoint = new("https://openrouter.ai/api/v1");

    public static IEmbeddingGenerator<string, Embedding<float>> CreateEmbeddingGenerator(string apiKey) =>
        new OpenAIClient(new ApiKeyCredential(apiKey), new OpenAIClientOptions { Endpoint = _endpoint })
            .GetEmbeddingClient(EmbeddingModel)
            .AsIEmbeddingGenerator();
}
