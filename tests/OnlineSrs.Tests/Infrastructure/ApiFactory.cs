using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OnlineSrs.Api.Infrastructure.Health;

namespace OnlineSrs.Tests.Infrastructure;

/// <summary>Starts the real API in memory. SQL Server is replaced by a fake so tests need no Docker.</summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public FakeDatabaseHealthChecker Database { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("Database:AutoMigrate", "false"); // tests need no SQL Server
        builder.UseSetting("Jwt:Key", TestJwt.Key);
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IDatabaseHealthChecker>();
            services.AddSingleton<IDatabaseHealthChecker>(Database);
        });
    }
}

public sealed class FakeDatabaseHealthChecker : IDatabaseHealthChecker
{
    public bool Reachable { get; set; } = true;

    public Task<bool> IsReachableAsync(CancellationToken cancellationToken) => Task.FromResult(Reachable);
}
