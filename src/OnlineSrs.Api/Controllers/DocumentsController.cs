using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineSrs.Api.Data.Entities;
using OnlineSrs.Api.Dtos;
using OnlineSrs.Api.Rules;
using OnlineSrs.Api.Services;

namespace OnlineSrs.Api.Controllers;

[ApiController]
[Route("api/applications/{applicationId:int}/documents")]
public class DocumentsController(IDocumentService documents) : ControllerBase
{
    /// <summary>Uploads or replaces the file for one required document type (US-06).</summary>
    /// <remarks>
    /// Only PDF, JPG and PNG files up to 5 MB are accepted, and only while the application is a draft or returned for correction.
    /// A replacement overwrites the old file and sets the check result back to Pending.
    /// </remarks>
    /// <response code="201">New document saved.</response>
    /// <response code="200">Existing document replaced.</response>
    /// <response code="409">BR-05: the application is locked.</response>
    /// <response code="422">The document type is not required (BR-04), or the file type, size or content is not accepted.</response>
    [HttpPut("~/api/applications/{applicationId:int}/documents/{documentTypeId:int}")]
    [Authorize(Roles = RoleNames.Applicant)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(20 * 1024 * 1024)] // above 5 MB, so the API answers with its own message
    [ProducesResponseType(typeof(ApplicationDocumentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApplicationDocumentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApplicationDocumentResponse>> Upload(
        int applicationId, int documentTypeId, IFormFile file, CancellationToken ct)
    {
        if (documentTypeId is < short.MinValue or > short.MaxValue)
        {
            return NotFound();
        }

        await using var stream = file.OpenReadStream();
        var result = await documents.UploadAsync(applicationId, (short)documentTypeId, file.FileName, file.Length, stream, ct);
        return result.Created
            ? Created($"/api/applications/{applicationId}/documents/{result.Document.DocumentId}/file", result.Document)
            : Ok(result.Document);
    }

    /// <summary>Downloads a stored file. Allowed for the applicant who owns it and for registrars (US-13).</summary>
    /// <response code="404">No such document, or the application belongs to someone else.</response>
    [HttpGet("{documentId:int}/file")]
    [Authorize(Roles = $"{RoleNames.Applicant},{RoleNames.RegistrarOfficer}")]
    [Produces("application/pdf", "image/jpeg", "image/png")]
    [ProducesResponseType(typeof(FileStreamResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Download(int applicationId, int documentId, CancellationToken ct)
    {
        var file = await documents.GetFileAsync(applicationId, documentId, ct);
        return File(file.Content, file.ContentType, file.DownloadName);
    }
}
