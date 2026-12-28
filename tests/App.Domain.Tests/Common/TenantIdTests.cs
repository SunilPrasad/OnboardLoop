using App.Domain.Common;

namespace App.Domain.Tests.Common;

public sealed class TenantIdTests
{
    [Fact]
    public void Tenant_id_is_refused_when_empty()
    {
        var create = () => new TenantId(Guid.Empty);

        create.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Tenant_ids_are_equal_when_their_values_match()
    {
        var value = Guid.NewGuid();

        new TenantId(value).Should().Be(new TenantId(value));
    }
}
