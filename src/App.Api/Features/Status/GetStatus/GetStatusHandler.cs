using App.Infrastructure.Persistence;

namespace App.Api.Features.Status.GetStatus;

public sealed class GetStatusHandler(AppDbContext db)
{
    public async Task<GetStatusResponse> HandleAsync(CancellationToken cancellationToken) =>
        new(await db.Database.CanConnectAsync(cancellationToken));
}
