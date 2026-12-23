using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineSrs.Api.Data.Entities;
using OnlineSrs.Api.Dtos;
using OnlineSrs.Api.Services;

namespace OnlineSrs.Api.Controllers;

[ApiController]
[Route("api/registrar/applications")]
[Authorize(Roles = RoleNames.RegistrarOfficer)]
public class RegistrarApplicationsController(IRegistrarReviewService review) : ControllerBase
{
    /// <summary>The review queue: Submitted and Under Review applications, oldest submission first (US-12).</summary>
    /// <param name="programId">Only this program.</param>
    /// <param name="statusId">2 (Submitted) or 3 (Under Review).</param>
    /// <param name="submittedFrom">First submission date, inclusive (yyyy-MM-dd).</param>
    /// <param name="submittedTo">Last submission date, inclusive (yyyy-MM-dd).</param>
    /// <param name="page">Page number, from 1.</param>
    /// <param name="pageSize">Rows per page, 1 to 100.</param>
    /// <param name="newestFirst">Sort by submission date, newest first.</param>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<QueueItem>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<QueueItem>>> Queue(
        [FromQuery] int? programId, [FromQuery] byte? statusId,
        [FromQuery] DateOnly? submittedFrom, [FromQuery] DateOnly? submittedTo,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] bool newestFirst = false,
        CancellationToken ct = default)
    {
        if (page < 1 || pageSize is < 1 or > 100)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, detail: "page must be 1 or more and pageSize between 1 and 100.");
        }

        return Ok(await review.QueueAsync(
            new QueueFilter(programId, statusId, submittedFrom, submittedTo, page, pageSize, newestFirst), ct));
    }

    /// <summary>Returns the application with the applicant's profile, documents and timeline (US-13). Has no side effects.</summary>
    [HttpGet("{applicationId:int}")]
    [ProducesResponseType(typeof(RegistrarApplicationDetail), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RegistrarApplicationDetail>> Get(int applicationId, CancellationToken ct) =>
        Ok(await review.GetAsync(applicationId, ct));

    /// <summary>Moves a Submitted application to Under Review. Does nothing if it is already Under Review (US-13).</summary>
    [HttpPost("{applicationId:int}/open-review")]
    [ProducesResponseType(typeof(RegistrarApplicationDetail), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RegistrarApplicationDetail>> OpenReview(int applicationId, CancellationToken ct) =>
        Ok(await review.OpenReviewAsync(applicationId, ct));

    /// <summary>Records the result of checking one document (US-13). Works only while the application is Under Review.</summary>
    /// <response code="409">The application is not Under Review.</response>
    /// <response code="422">A note is required for Not Valid.</response>
    [HttpPut("{applicationId:int}/documents/{documentId:int}/verification")]
    [ProducesResponseType(typeof(ApplicationDocumentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApplicationDocumentResponse>> Verify(
        int applicationId, int documentId, VerifyDocumentRequest request, CancellationToken ct) =>
        Ok(await review.VerifyDocumentAsync(applicationId, documentId, request, ct));

    /// <summary>Returns the application for correction (US-14). Needs a note and at least one document marked Not Valid.</summary>
    /// <response code="422">BR-08 (no note) or FLAGGED_DOCUMENT_REQUIRED.</response>
    [HttpPost("{applicationId:int}/return")]
    [ProducesResponseType(typeof(RegistrarApplicationDetail), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<RegistrarApplicationDetail>> Return(int applicationId, ReturnRequest request, CancellationToken ct) =>
        Ok(await review.ReturnAsync(applicationId, request.Note, ct));

    /// <summary>Approves the application (US-15). Every required document must be Verified and a seat must be free.</summary>
    /// <response code="409">BR-03: the intake is full. The body suggests the waitlist.</response>
    /// <response code="422">BR-04: a required document is not Verified.</response>
    [HttpPost("{applicationId:int}/approve")]
    [ProducesResponseType(typeof(RegistrarApplicationDetail), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<RegistrarApplicationDetail>> Approve(int applicationId, CancellationToken ct) =>
        Ok(await review.ApproveAsync(applicationId, ct));

    /// <summary>Rejects the application (US-15). A written reason is required.</summary>
    /// <response code="422">BR-08: no reason.</response>
    [HttpPost("{applicationId:int}/reject")]
    [ProducesResponseType(typeof(RegistrarApplicationDetail), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<RegistrarApplicationDetail>> Reject(int applicationId, RejectRequest request, CancellationToken ct) =>
        Ok(await review.RejectAsync(applicationId, request.Reason, ct));

    /// <summary>Puts the application on the waitlist (US-15).</summary>
    [HttpPost("{applicationId:int}/waitlist")]
    [ProducesResponseType(typeof(RegistrarApplicationDetail), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RegistrarApplicationDetail>> Waitlist(int applicationId, CancellationToken ct) =>
        Ok(await review.WaitlistAsync(applicationId, ct));
}
