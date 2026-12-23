using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineSrs.Api.Data.Entities;
using OnlineSrs.Api.Dtos;
using OnlineSrs.Api.Services;

namespace OnlineSrs.Api.Controllers;

[ApiController]
[Route("api/admin/registrars")]
[Authorize(Roles = RoleNames.Administrator)]
public class AdminRegistrarsController(IRegistrarService registrars) : ControllerBase
{
    /// <summary>Creates a registrar officer account (US-20). Administrator only.</summary>
    /// <response code="201">Account created with the Registrar Officer role.</response>
    /// <response code="400">A field is missing or invalid.</response>
    /// <response code="403">The caller is not an administrator.</response>
    /// <response code="409">The email is already registered.</response>
    [HttpPost]
    [ProducesResponseType(typeof(RegistrarResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RegistrarResponse>> Create(CreateRegistrarRequest request, CancellationToken ct)
    {
        var registrar = await registrars.CreateAsync(request, ct);
        return Created($"/api/admin/registrars/{registrar.UserId}", registrar);
    }

    /// <summary>Lists all registrar officer accounts. Administrator only.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<RegistrarResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<RegistrarResponse>>> List(CancellationToken ct) =>
        Ok(await registrars.ListAsync(ct));

    /// <summary>Reactivates a registrar account. Administrator only.</summary>
    /// <response code="404">No registrar account has this id.</response>
    [HttpPost("{userId:int}/activate")]
    [ProducesResponseType(typeof(RegistrarResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RegistrarResponse>> Activate(int userId, CancellationToken ct) =>
        Ok(await registrars.SetActiveAsync(userId, true, ct));

    /// <summary>Deactivates a registrar account, so its owner can no longer log in (US-20). Administrator only.</summary>
    /// <response code="404">No registrar account has this id.</response>
    [HttpPost("{userId:int}/deactivate")]
    [ProducesResponseType(typeof(RegistrarResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RegistrarResponse>> Deactivate(int userId, CancellationToken ct) =>
        Ok(await registrars.SetActiveAsync(userId, false, ct));
}
