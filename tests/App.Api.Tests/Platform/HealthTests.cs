using System.Net;
using App.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace App.Api.Tests.Platform;

public sealed class HealthTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    [Theory, Trait("AC", "AC-PLAT-001.2")]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task Health_is_ok_when_the_database_is_up(string path)
    {
        var response = await api.CreateClient().GetAsync(path);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact, Trait("AC", "AC-PLAT-001.2")]
    public async Task App_is_live_but_not_ready_when_the_database_is_down()
    {
        await using var isolated = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseSetting("ConnectionStrings:Database", "Host=127.0.0.1;Port=1;Database=none;Timeout=2"));
        var client = isolated.CreateClient();

        (await client.GetAsync("/health/live")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await client.GetAsync("/health/ready")).StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }

    [Fact, Trait("AC", "AC-PLAT-001.3")]
    public async Task Vector_extension_is_installed_by_the_migrations()
    {
        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var extensions = await db.Database
            .SqlQuery<string>($"select extname as \"Value\" from pg_extension")
            .ToListAsync();

        extensions.Should().Contain("vector");
    }
}
