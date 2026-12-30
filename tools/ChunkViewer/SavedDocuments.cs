using App.Domain.Common;
using App.Domain.Documents;
using App.Infrastructure;
using App.Infrastructure.Ai;
using App.Infrastructure.Documents;
using App.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ChunkViewer;

/// <summary>Saves and searches documents in the local database, for one sample company.</summary>
internal static class SavedDocuments
{
    // There is no sign-in yet, so everything saved by this tool belongs to this company.
    private static readonly TenantId _sampleCompany = new(new Guid("5a3b1c00-0000-4000-8000-000000000001"));

    public static async Task<bool> SaveAsync(string name, IReadOnlyList<Chunk> chunks, ChunkEmbedder embedder)
    {
        await using var services = CreateServices();
        await using var scope = services.CreateAsyncScope();
        var store = OpenStore(scope);
        if (await store.IsSavedAsync(name, CancellationToken.None))
        {
            return false;
        }

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (!await db.Tenants.AnyAsync())
        {
            db.Tenants.Add(new Tenant { Id = _sampleCompany, Name = "Sample company" });
        }

        var embedded = await embedder.EmbedAsync(chunks, CancellationToken.None);
        await store.SaveAsync(name, OpenRouter.EmbeddingModel, embedded, CancellationToken.None);
        return true;
    }

    public static async Task<IReadOnlyList<ChunkMatch>> SearchAsync(ReadOnlyMemory<float> question)
    {
        await using var services = CreateServices();
        await using var scope = services.CreateAsyncScope();
        return await OpenStore(scope).SearchAsync(question, OpenRouter.EmbeddingModel, count: 5, CancellationToken.None);
    }

    private static DocumentStore OpenStore(AsyncServiceScope scope)
    {
        scope.ServiceProvider.GetRequiredService<CurrentTenant>().Set(_sampleCompany);
        return scope.ServiceProvider.GetRequiredService<DocumentStore>();
    }

    // The connection string is the one already saved for the API and the worker.
    private static ServiceProvider CreateServices() =>
        new ServiceCollection()
            .AddLogging(logging => logging.SetMinimumLevel(LogLevel.Warning))
            .AddInfrastructure(new ConfigurationBuilder().AddUserSecrets(typeof(SavedDocuments).Assembly).Build())
            .BuildServiceProvider();
}
