using Microsoft.Data.SqlClient;
using OnlineSrs.Api.Data;

namespace OnlineSrs.Api.Infrastructure.Health;

/// <summary>
/// Opens a connection and runs <c>SELECT 1</c>. The probe connects to <c>master</c>, so it reports
/// "server reachable and login accepted" even before the application database has been created.
/// </summary>
public sealed class SqlServerHealthChecker(
    IConfiguration configuration,
    ILogger<SqlServerHealthChecker> logger) : IDatabaseHealthChecker
{
    public async Task<bool> IsReachableAsync(CancellationToken cancellationToken)
    {
        try
        {
            var builder = new SqlConnectionStringBuilder(DatabaseConnection.Resolve(configuration))
            {
                InitialCatalog = "master",
                ConnectTimeout = 5
            };

            await using var connection = new SqlConnection(builder.ConnectionString);
            await connection.OpenAsync(cancellationToken);

            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT 1";
            var result = await command.ExecuteScalarAsync(cancellationToken);
            return result is int value && value == 1;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Database health probe failed.");
            return false;
        }
    }
}
