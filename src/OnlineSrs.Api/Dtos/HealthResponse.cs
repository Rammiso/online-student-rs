namespace OnlineSrs.Api.Dtos;

/// <summary>Result of the health check.</summary>
/// <param name="Status">"healthy" or "unhealthy".</param>
/// <param name="Database">"ok" when SQL Server answered, otherwise "unreachable".</param>
public sealed record HealthResponse(string Status, string Database);
