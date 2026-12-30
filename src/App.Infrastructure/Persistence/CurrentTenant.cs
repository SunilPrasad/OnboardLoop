using App.Domain.Common;

namespace App.Infrastructure.Persistence;

/// <summary>
/// The company this unit of work belongs to. It is set once, on the server, and never from client input.
/// When it is not set, no company's rows are visible.
/// </summary>
public sealed class CurrentTenant
{
    public TenantId? Id { get; private set; }

    public void Set(TenantId id)
    {
        if (Id is not null && Id != id)
        {
            throw new InvalidOperationException("The tenant cannot change during one unit of work.");
        }

        Id = id;
    }

    public TenantId Require() => Id ?? throw new InvalidOperationException("No tenant is set.");
}
