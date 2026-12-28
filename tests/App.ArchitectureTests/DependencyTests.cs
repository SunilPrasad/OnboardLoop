using App.Domain.Common;
using App.Infrastructure;
using NetArchTest.Rules;

namespace App.ArchitectureTests;

public sealed class DependencyTests
{
    [Fact]
    public void Domain_depends_on_no_framework_or_outer_layer()
    {
        var result = Types.InAssembly(typeof(TenantId).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore", "Npgsql", "UglyToad", "App.Infrastructure", "App.Api")
            .GetResult();

        result.IsSuccessful.Should().BeTrue();
    }

    [Fact]
    public void Infrastructure_does_not_depend_on_the_api()
    {
        var result = Types.InAssembly(typeof(InfrastructureServices).Assembly)
            .ShouldNot()
            .HaveDependencyOn("App.Api")
            .GetResult();

        result.IsSuccessful.Should().BeTrue();
    }
}
