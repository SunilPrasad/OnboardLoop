namespace App.Api.Features.Status.GetStatus;

public static class GetStatusEndpoint
{
    public static void MapGetStatus(this IEndpointRouteBuilder routes) =>
        routes.MapGet("/status", (GetStatusHandler handler, CancellationToken cancellationToken) =>
                handler.HandleAsync(cancellationToken))
            .WithName("GetStatus")
            .AllowAnonymous();
}
