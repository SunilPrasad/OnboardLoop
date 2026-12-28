using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace App.ArchitectureTests;

public sealed class EndpointAccessTests
{
    [Fact]
    public async Task Every_endpoint_declares_who_may_call_it()
    {
        await using var api = new WebApplicationFactory<Program>();

        var endpoints = api.Services.GetServices<EndpointDataSource>().SelectMany(source => source.Endpoints).ToList();
        var undeclared = endpoints
            .Where(endpoint => endpoint.Metadata.GetMetadata<IAuthorizeData>() is null
                && endpoint.Metadata.GetMetadata<IAllowAnonymous>() is null)
            .Select(endpoint => endpoint.DisplayName);

        endpoints.Should().NotBeEmpty();
        undeclared.Should().BeEmpty();
    }
}
