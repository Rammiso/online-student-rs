using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineSrs.Api.Data.Entities;
using OnlineSrs.Api.Dtos;
using OnlineSrs.Api.Infrastructure.Security;
using OnlineSrs.Api.Services;

namespace OnlineSrs.Api.Controllers;

[ApiController]
[Route("api/applicant/profile")]
[Authorize(Roles = RoleNames.Applicant)]
public class ApplicantProfileController(IApplicantProfileService profiles, ICurrentUser currentUser) : ControllerBase
{
    /// <summary>Returns the saved profile of the signed-in applicant (US-03).</summary>
    /// <response code="404">No profile has been saved yet.</response>
    [HttpGet]
    [ProducesResponseType(typeof(ProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProfileResponse>> Get(CancellationToken ct) =>
        Ok(await profiles.GetAsync(currentUser.UserId, ct));

    /// <summary>Creates or replaces the profile (US-03). Required: all fields. Grade 12 result is 0 to 700.</summary>
    /// <response code="400">A field is empty or out of range. The errors are listed per field.</response>
    [HttpPut]
    [ProducesResponseType(typeof(ProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ProfileResponse>> Save(ProfileRequest request, CancellationToken ct) =>
        Ok(await profiles.SaveAsync(currentUser.UserId, request, ct));
}
