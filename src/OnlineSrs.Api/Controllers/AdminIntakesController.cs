using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineSrs.Api.Data.Entities;
using OnlineSrs.Api.Dtos;
using OnlineSrs.Api.Services;

namespace OnlineSrs.Api.Controllers;

[ApiController]
[Route("api/admin/intakes")]
[Authorize(Roles = RoleNames.Administrator)]
public class AdminIntakesController(IIntakeService intakes) : ControllerBase
{
    /// <summary>Lists intakes with seats used, seats left and whether they are open. Optional filter by program.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<IntakeResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<IntakeResponse>>> List([FromQuery] int? programId, CancellationToken ct) =>
        Ok(await intakes.ListAsync(programId, ct));

    /// <summary>Returns one intake.</summary>
    [HttpGet("{intakeId:int}")]
    [ProducesResponseType(typeof(IntakeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IntakeResponse>> Get(int intakeId, CancellationToken ct) =>
        Ok(await intakes.GetAsync(intakeId, ct));

    /// <summary>Creates an intake with capacity and deadline (US-19).</summary>
    /// <response code="400">The deadline is not before the start date, the capacity is not above 0, or the academic year is not YYYY/YYYY.</response>
    /// <response code="404">The program does not exist.</response>
    /// <response code="409">The program already has an intake for this academic year.</response>
    [HttpPost]
    [ProducesResponseType(typeof(IntakeResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<IntakeResponse>> Create(IntakeCreateRequest request, CancellationToken ct)
    {
        var created = await intakes.CreateAsync(request, ct);
        return Created($"/api/admin/intakes/{created.IntakeId}", created);
    }

    /// <summary>Updates an intake (US-19).</summary>
    /// <response code="422">The new capacity is lower than the approved and enrolled count (BR-03).</response>
    [HttpPut("{intakeId:int}")]
    [ProducesResponseType(typeof(IntakeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<IntakeResponse>> Update(int intakeId, IntakeUpdateRequest request, CancellationToken ct) =>
        Ok(await intakes.UpdateAsync(intakeId, request, ct));
}
