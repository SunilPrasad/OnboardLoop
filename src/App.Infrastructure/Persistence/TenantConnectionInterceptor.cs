using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace App.Infrastructure.Persistence;

/// <summary>
/// Tells PostgreSQL which company is active each time a connection opens, so row-level security can hide
/// every other company's rows. Always sets the value, because connections are reused.
/// </summary>
internal sealed class TenantConnectionInterceptor : DbConnectionInterceptor
{
    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        using var command = CreateCommand(connection, eventData);
        command.ExecuteNonQuery();
    }

    public override async Task ConnectionOpenedAsync(
        DbConnection connection, ConnectionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        await using var command = CreateCommand(connection, eventData);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static DbCommand CreateCommand(DbConnection connection, ConnectionEndEventData eventData)
    {
        var command = connection.CreateCommand();
        command.CommandText = "select set_config('app.tenant_id', @tenant_id, false)";
        var parameter = command.CreateParameter();
        parameter.ParameterName = "tenant_id";
        parameter.Value = (eventData.Context as AppDbContext)?.CurrentTenantId?.ToString() ?? "";
        command.Parameters.Add(parameter);
        return command;
    }
}
