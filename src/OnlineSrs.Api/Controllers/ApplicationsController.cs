using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineSrs.Api.Data.Entities;
using OnlineSrs.Api.Dtos;
using OnlineSrs.Api.Services;

namespace OnlineSrs.Api.Controllers;

[ApiController]
[Route("api/applications")]
[Authorize(Roles = RoleNames.Applicant)]
public class ApplicationsController(IApplicationService applications, ISeatResponseService seats, IAdmissionLetterService letters) : ControllerBase
{
    /// <summary>Starts a draft application for an intake (US-05).</summary>
    /// <remarks>The draft gets a tracking number such as APP-2027-00123 and a first timeline entry.</remarks>
    /// <response code="404">The intake does not exist.</response>
    /// <response code="409">BR-01: the applicant already has an active application for this intake.</response>
    /// <response code="422">BR-02 (deadline passed), PROGRAM_INACTIVE, or PROFILE_REQUIRED (save the profile first).</response>
    [HttpPost]
    [ProducesResponseType(typeof(ApplicationDetail), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApplicationDetail>> Start(StartApplicationRequest request, CancellationToken ct)
    {
        var created = await applications.StartAsync(request.IntakeId!.Value, ct);
        return CreatedAtAction(nameof(Get), new { applicationId = created.ApplicationId }, created);
    }

    /// <summary>Lists the signed-in applicant's own applications, newest first (US-08).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ApplicationSummary>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ApplicationSummary>>> List(CancellationToken ct) =>
        Ok(await applications.ListAsync(ct));

    /// <summary>Returns one application with its documents, flagged documents and timeline (US-08).</summary>
    /// <response code="404">No such application, or it belongs to another applicant.</response>
    [HttpGet("{applicationId:int}")]
    [ProducesResponseType(typeof(ApplicationDetail), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApplicationDetail>> Get(int applicationId, CancellationToken ct) =>
        Ok(await applications.GetAsync(applicationId, ct));

    /// <summary>Finds an application by tracking number (US-08).</summary>
    /// <response code="404">No application with this number was found for the signed-in applicant.</response>
    [HttpGet("by-tracking/{trackingNumber}")]
    [ProducesResponseType(typeof(ApplicationDetail), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApplicationDetail>> GetByTracking(string trackingNumber, CancellationToken ct) =>
        Ok(await applications.GetByTrackingAsync(trackingNumber, ct));

    /// <summary>Submits a draft, or resubmits a returned application (US-07, US-09).</summary>
    /// <remarks>Every required document must be uploaded and the Grade 12 result must reach the program minimum.
    /// A draft needs an open deadline. A returned application can be resubmitted after the deadline (BR-02).</remarks>
    /// <response code="409">BR-05: the application is already submitted.</response>
    /// <response code="422">BR-02 deadline, BR-04 missing documents (the body lists them), ELIGIBILITY (the body shows the minimum).</response>
    [HttpPost("{applicationId:int}/submit")]
    [ProducesResponseType(typeof(ApplicationDetail), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApplicationDetail>> Submit(int applicationId, CancellationToken ct) =>
        Ok(await applications.SubmitAsync(applicationId, ct));

    /// <summary>Accepts an approved seat. The status becomes Enrolled and a student ID is generated (US-10).</summary>
    /// <response code="409">BR-07: the application is not Approved.</response>
    [HttpPost("{applicationId:int}/accept")]
    [ProducesResponseType(typeof(ApplicationDetail), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApplicationDetail>> Accept(int applicationId, CancellationToken ct) =>
        Ok(await seats.AcceptAsync(applicationId, ct));

    /// <summary>Declines an approved seat (US-10). The seat goes to the longest-waiting waitlisted applicant, if any (US-16, BR-09).</summary>
    /// <response code="409">BR-07: the application is not Approved.</response>
    [HttpPost("{applicationId:int}/decline")]
    [ProducesResponseType(typeof(ApplicationDetail), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApplicationDetail>> Decline(int applicationId, CancellationToken ct) =>
        Ok(await seats.DeclineAsync(applicationId, ct));

    /// <summary>Downloads the admission letter as a PDF (US-17). Only for Approved and Enrolled applications.</summary>
    /// <response code="409">LETTER_NOT_AVAILABLE: the application is in another status.</response>
    [HttpGet("{applicationId:int}/admission-letter")]
    [Produces("application/pdf")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AdmissionLetter(int applicationId, CancellationToken ct)
    {
        var letter = await letters.BuildAsync(applicationId, ct);
        return File(letter.Content, "application/pdf", letter.FileName);
    }
}
