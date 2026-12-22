namespace OnlineSrs.Api.Infrastructure.Health;

/// <summary>Checks whether the SQL Server instance can be reached.</summary>
public interface IDatabaseHealthChecker
{
    Task<bool> IsReachableAsync(CancellationToken cancellationToken);
}
