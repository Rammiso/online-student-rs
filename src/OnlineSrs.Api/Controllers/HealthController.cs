using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineSrs.Api.Dtos;
using OnlineSrs.Api.Infrastructure.Health;

namespace OnlineSrs.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/health")]
public class HealthController(IDatabaseHealthChecker databaseHealthChecker) : ControllerBase
{
    /// <summary>Checks that the API is running and that SQL Server is reachable.</summary>
    /// <response code="200">The API and the database are up.</response>
    /// <response code="503">The API is up but the database cannot be reached.</response>
    [HttpGet]
    [ProducesResponseType(typeof(HealthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HealthResponse), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<HealthResponse>> Get(CancellationToken cancellationToken)
    {
        var reachable = await databaseHealthChecker.IsReachableAsync(cancellationToken);

        return reachable
            ? Ok(new HealthResponse("healthy", "ok"))
            : StatusCode(StatusCodes.Status503ServiceUnavailable, new HealthResponse("unhealthy", "unreachable"));
    }
}
