using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineSrs.Api.Data.Entities;
using OnlineSrs.Api.Dtos;
using OnlineSrs.Api.Services;

namespace OnlineSrs.Api.Controllers;

[ApiController]
[Route("api/programs")]
[Authorize(Roles = RoleNames.Applicant)]
public class ProgramsController(IProgramCatalogService catalog) : ControllerBase
{
    /// <summary>Lists intakes of active programs for browsing (US-04).</summary>
    /// <remarks>Open intakes come first. An intake whose deadline has passed is included with <c>isOpen: false</c>, so the client can disable Apply.</remarks>
    [HttpGet("open")]
    [ProducesResponseType(typeof(IReadOnlyList<OpenProgramResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OpenProgramResponse>>> Open(CancellationToken ct) =>
        Ok(await catalog.ListAsync(ct));
}
