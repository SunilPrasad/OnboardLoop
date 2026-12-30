using App.Api.Tests.Platform;
using App.Domain.Common;
using App.Domain.Documents;
using App.Infrastructure.Documents;
using App.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace App.Api.Tests.Documents;

public sealed class DocumentStoreTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private const string Model = "test-model";

    [Fact, Trait("AC", "AC-DOC-003.1")]
    public async Task Saved_chunks_are_found_closest_first_with_the_same_score_as_the_domain()
    {
        var tenantId = NewTenantId();
        EmbeddedChunk[] chunks = [Embedded("unrelated", 0, 1), Embedded("same meaning", 2, 0), Embedded("similar", 1, 1)];
        await SaveAsync(tenantId, "guide.pdf", chunks);

        await using var scope = await api.CreateTenantScopeAsync(tenantId);
        var question = Embedding(1, 0);
        var matches = await Store(scope).SearchAsync(question, Model, count: 2, CancellationToken.None);

        matches.Should().BeEquivalentTo(
            ChunkSearch.Closest(question, chunks, count: 2),
            options => options.WithStrictOrdering()
                .Using<double>(score => score.Subject.Should().BeApproximately(score.Expectation, 0.0001))
                .WhenTypeIs<double>());
    }

    [Fact, Trait("AC", "AC-DOC-003.2")]
    public async Task Document_is_saved_only_once()
    {
        var tenantId = NewTenantId();
        await SaveAsync(tenantId, "guide.pdf", [Embedded("text", 1, 0)]);

        await using var scope = await api.CreateTenantScopeAsync(tenantId);
        (await Store(scope).IsSavedAsync("guide.pdf", CancellationToken.None)).Should().BeTrue();
        (await Store(scope).IsSavedAsync("other.pdf", CancellationToken.None)).Should().BeFalse();
        var saveAgain = () => SaveAsync(tenantId, "guide.pdf", [Embedded("text", 1, 0)]);
        await saveAgain.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact, Trait("AC", "AC-DOC-003.3")]
    public async Task Embeddings_from_another_model_are_not_searched()
    {
        var tenantId = NewTenantId();
        await SaveAsync(tenantId, "guide.pdf", [Embedded("text", 1, 0)]);

        await using var scope = await api.CreateTenantScopeAsync(tenantId);
        var matches = await Store(scope).SearchAsync(Embedding(1, 0), "another-model", count: 5, CancellationToken.None);

        matches.Should().BeEmpty();
    }

    [Fact, Trait("AC", "AC-DOC-003.4")]
    public async Task Search_never_finds_another_companys_chunks()
    {
        await SaveAsync(NewTenantId(), "secret.pdf", [Embedded("secret", 1, 0)]);

        await using var scope = await api.CreateTenantScopeAsync(NewTenantId());
        var matches = await Store(scope).SearchAsync(Embedding(1, 0), Model, count: 5, CancellationToken.None);

        matches.Should().BeEmpty();
    }

    // Plain SQL skips the EF Core filter, so these tests prove that PostgreSQL protects the rows by itself.
    [Theory, Trait("AC", "AC-DOC-003.4")]
    [InlineData("select count(*)::int as \"Value\" from tenants", 1)] // Its own company row.
    [InlineData("select count(*)::int as \"Value\" from source_documents", 0)]
    [InlineData("select count(*)::int as \"Value\" from chunks", 0)]
    public async Task Database_hides_other_companies_rows(string countRows, int visibleToAnotherCompany)
    {
        var owner = NewTenantId();
        await SaveAsync(owner, "secret.pdf", [Embedded("secret", 1, 0)]);

        await using var ownerScope = await api.CreateTenantScopeAsync(owner);
        await using var otherScope = await api.CreateTenantScopeAsync(NewTenantId());
        await using var noTenantScope = api.Services.CreateAsyncScope();

        (await Db(ownerScope).Database.SqlQueryRaw<int>(countRows).SingleAsync()).Should().Be(1);
        (await Db(otherScope).Database.SqlQueryRaw<int>(countRows).SingleAsync()).Should().Be(visibleToAnotherCompany);
        (await Db(noTenantScope).Database.SqlQueryRaw<int>(countRows).SingleAsync()).Should().Be(0);
    }

    [Fact, Trait("AC", "AC-DOC-003.4")]
    public async Task Database_refuses_adding_rows_to_another_company()
    {
        var owner = NewTenantId();
        await SaveAsync(owner, "guide.pdf", [Embedded("text", 1, 0)]);
        await using var ownerScope = await api.CreateTenantScopeAsync(owner);
        var documentId = await Db(ownerScope).SourceDocuments.Select(document => document.Id).SingleAsync();

        await using var otherScope = await api.CreateTenantScopeAsync(NewTenantId());
        var db = Db(otherScope).Database;
        Func<Task>[] inserts =
        [
            () => db.ExecuteSqlAsync($"insert into tenants (id, name) values ({Guid.NewGuid()}, 'x')"),
            () => db.ExecuteSqlAsync(
                $"insert into source_documents (tenant_id, id, name, embedding_model) values ({owner.Value}, {Guid.NewGuid()}, 'x', 'x')"),
            () => db.ExecuteSqlAsync(
                $"""
                insert into chunks (tenant_id, id, document_id, position, headings, text, first_page, last_page, embedding)
                values ({owner.Value}, {Guid.NewGuid()}, {documentId}, 2, array[]::text[], 'x', 1, 1, array_fill(1, array[1536])::vector)
                """),
        ];

        foreach (var insert in inserts)
        {
            (await insert.Should().ThrowAsync<PostgresException>()).Which.MessageText.Should().Contain("row-level security");
        }
    }

    [Theory, Trait("AC", "AC-DOC-003.4")]
    [InlineData("update tenants set name = 'x'")]
    [InlineData("update source_documents set name = 'x'")]
    [InlineData("update chunks set text = 'x'")]
    [InlineData("delete from tenants")]
    [InlineData("delete from source_documents")]
    [InlineData("delete from chunks")]
    public async Task Database_refuses_changing_or_deleting_saved_rows(string sql)
    {
        await using var scope = await api.CreateTenantScopeAsync(NewTenantId());

        var change = () => Db(scope).Database.ExecuteSqlRawAsync(sql);

        (await change.Should().ThrowAsync<PostgresException>())
            .Which.SqlState.Should().Be(PostgresErrorCodes.InsufficientPrivilege);
    }

    [Fact, Trait("AC", "AC-DOC-003.4")]
    public async Task Every_table_with_a_tenant_has_exactly_one_forced_isolation_policy()
    {
        await using var scope = api.Services.CreateAsyncScope();

        var unprotected = await Db(scope).Database.SqlQuery<string>($"""
            select c.relname::text as "Value"
            from pg_class c
            where c.relkind in ('r', 'p') and c.relnamespace = 'public'::regnamespace
              and (c.relname = 'tenants'
                or exists (select 1 from pg_attribute a where a.attrelid = c.oid and a.attname = 'tenant_id'))
              and not (c.relrowsecurity and c.relforcerowsecurity
                and (select count(*) from pg_policy p where p.polrelid = c.oid) = 1)
            """).ToListAsync();

        unprotected.Should().BeEmpty();
    }

    private async Task SaveAsync(TenantId tenantId, string name, EmbeddedChunk[] chunks)
    {
        await using var scope = await api.CreateTenantScopeAsync(tenantId);
        await Store(scope).SaveAsync(name, Model, chunks, CancellationToken.None);
    }

    private static DocumentStore Store(AsyncServiceScope scope) => scope.ServiceProvider.GetRequiredService<DocumentStore>();

    private static AppDbContext Db(AsyncServiceScope scope) => scope.ServiceProvider.GetRequiredService<AppDbContext>();

    private static TenantId NewTenantId() => new(Guid.NewGuid());

    private static EmbeddedChunk Embedded(string text, float first, float second) =>
        new(new Chunk(["Costs", "Nursing"], text, 1, 2), Embedding(first, second));

    private static ReadOnlyMemory<float> Embedding(float first, float second)
    {
        var embedding = new float[StoredChunk.EmbeddingSize];
        (embedding[0], embedding[1]) = (first, second);
        return embedding;
    }
}
