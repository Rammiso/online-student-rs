using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineSrs.Api.Data.Entities;
using OnlineSrs.Api.Dtos;
using OnlineSrs.Api.Infrastructure.Errors;
using OnlineSrs.Api.Services;

namespace OnlineSrs.Api.Controllers;

[ApiController]
[Route("api/admin/reports")]
[Authorize(Roles = RoleNames.Administrator)]
public class AdminReportsController(IReportService reports) : ControllerBase
{
    /// <summary>Applications per program and status, and seats used against capacity (US-21).</summary>
    /// <param name="intakeId">The intake to report on. Leave empty for all intakes.</param>
    /// <response code="404">The intake does not exist.</response>
    [HttpGet("applications")]
    [ProducesResponseType(typeof(ApplicationReport), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApplicationReport>> Applications([FromQuery] int? intakeId, CancellationToken ct) =>
        Ok(await reports.GetApplicationReportAsync(intakeId, ct));

    /// <summary>Downloads the same report as a CSV or PDF file (US-22).</summary>
    /// <param name="format">csv (default) or pdf.</param>
    /// <response code="400">Unknown format.</response>
    [HttpGet("applications/export")]
    [Produces("text/csv", "application/pdf")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Export([FromQuery] int? intakeId, [FromQuery] string format = "csv", CancellationToken ct = default)
    {
        if (!string.Equals(format, "csv", StringComparison.OrdinalIgnoreCase) && !string.Equals(format, "pdf", StringComparison.OrdinalIgnoreCase))
        {
            throw new AppException(StatusCodes.Status400BadRequest, ErrorCodes.ValidationFailed, "format must be csv or pdf.");
        }

        var file = await reports.ExportAsync(intakeId, format, ct);
        return File(file.Content, file.ContentType, file.FileName);
    }
}
