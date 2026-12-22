using Microsoft.Data.SqlClient;

namespace OnlineSrs.Api.Data;

/// <summary>
/// Builds the SQL Server connection string. The password is never stored in the repository:
/// it is taken from the <c>MSSQL_SA_PASSWORD</c> setting (environment variable, <c>.env</c> file in
/// development, or user-secrets) unless the configured connection string already contains one.
/// </summary>
public static class DatabaseConnection
{
    public const string ConnectionName = "DefaultConnection";
    public const string PasswordSetting = "MSSQL_SA_PASSWORD";

    public static string Resolve(IConfiguration configuration)
    {
        var raw = configuration.GetConnectionString(ConnectionName);
        if (string.IsNullOrWhiteSpace(raw))
        {
            throw new InvalidOperationException(
                $"Connection string 'ConnectionStrings:{ConnectionName}' is not configured.");
        }

        var builder = new SqlConnectionStringBuilder(raw);
        if (string.IsNullOrEmpty(builder.Password) && !builder.IntegratedSecurity)
        {
            var password = configuration[PasswordSetting];
            if (!string.IsNullOrWhiteSpace(password))
            {
                builder.Password = password;
            }
        }

        return builder.ConnectionString;
    }
}
