using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineSrs.Api.Data.Entities;
using OnlineSrs.Api.Dtos;
using OnlineSrs.Api.Services;

namespace OnlineSrs.Api.Controllers;

[ApiController]
[Route("api/admin/programs")]
[Authorize(Roles = RoleNames.Administrator)]
public class AdminProgramsController(IProgramService programs) : ControllerBase
{
    /// <summary>Lists all programs, active or not, with their required documents (US-18).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ProgramResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ProgramResponse>>> List(CancellationToken ct) =>
        Ok(await programs.ListAsync(ct));

    /// <summary>Returns one program.</summary>
    [HttpGet("{programId:int}")]
    [ProducesResponseType(typeof(ProgramResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProgramResponse>> Get(int programId, CancellationToken ct) =>
        Ok(await programs.GetAsync(programId, ct));

    /// <summary>Creates a program (US-18). Set its required documents afterwards with PUT .../requirements.</summary>
    /// <response code="404">The department does not exist.</response>
    /// <response code="409">A program with this name exists.</response>
    [HttpPost]
    [ProducesResponseType(typeof(ProgramResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProgramResponse>> Create(ProgramRequest request, CancellationToken ct)
    {
        var created = await programs.CreateAsync(request, ct);
        return Created($"/api/admin/programs/{created.ProgramId}", created);
    }

    /// <summary>Updates the details of a program.</summary>
    [HttpPut("{programId:int}")]
    [ProducesResponseType(typeof(ProgramResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProgramResponse>> Update(int programId, ProgramRequest request, CancellationToken ct) =>
        Ok(await programs.UpdateAsync(programId, request, ct));

    /// <summary>Replaces the set of documents that applicants must upload for this program (BR-04).</summary>
    /// <remarks>Send the complete list of document type ids. Ids that are not in the list are removed.</remarks>
    /// <response code="422">One of the ids is not a document type.</response>
    [HttpPut("{programId:int}/requirements")]
    [ProducesResponseType(typeof(ProgramResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ProgramResponse>> SetRequirements(
        int programId, ProgramRequirementsRequest request, CancellationToken ct) =>
        Ok(await programs.SetRequirementsAsync(programId, request.DocumentTypeIds!, ct));

    /// <summary>Makes the program available again.</summary>
    [HttpPost("{programId:int}/activate")]
    [ProducesResponseType(typeof(ProgramResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProgramResponse>> Activate(int programId, CancellationToken ct) =>
        Ok(await programs.SetActiveAsync(programId, true, ct));

    /// <summary>Stops new applications for the program. Existing applications are not changed (US-18).</summary>
    [HttpPost("{programId:int}/deactivate")]
    [ProducesResponseType(typeof(ProgramResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProgramResponse>> Deactivate(int programId, CancellationToken ct) =>
        Ok(await programs.SetActiveAsync(programId, false, ct));
}
