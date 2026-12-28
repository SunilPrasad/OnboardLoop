using System.Net.Http.Json;
using App.Api.Features.Status.GetStatus;
using App.Api.Tests.Platform;

namespace App.Api.Tests.Features.Status;

public sealed class GetStatusEndpointTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    [Fact, Trait("AC", "AC-PLAT-001.1")]
    public async Task Status_reports_the_database_as_reachable()
    {
        var status = await api.CreateClient().GetFromJsonAsync<GetStatusResponse>("/api/status");

        status.Should().Be(new GetStatusResponse(IsDatabaseReachable: true));
    }
}
