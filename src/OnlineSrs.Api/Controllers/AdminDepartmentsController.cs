using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineSrs.Api.Data.Entities;
using OnlineSrs.Api.Dtos;
using OnlineSrs.Api.Services;

namespace OnlineSrs.Api.Controllers;

[ApiController]
[Route("api/admin/departments")]
[Authorize(Roles = RoleNames.Administrator)]
public class AdminDepartmentsController(IDepartmentService departments) : ControllerBase
{
    /// <summary>Lists the departments. Administrator only.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<DepartmentResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DepartmentResponse>>> List(CancellationToken ct) =>
        Ok(await departments.ListAsync(ct));

    /// <summary>Creates a department that can own programs (US-18). Administrator only.</summary>
    /// <response code="409">A department with this name exists.</response>
    [HttpPost]
    [ProducesResponseType(typeof(DepartmentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DepartmentResponse>> Create(DepartmentRequest request, CancellationToken ct)
    {
        var created = await departments.CreateAsync(request, ct);
        return Created($"/api/admin/departments/{created.DepartmentId}", created);
    }
}
