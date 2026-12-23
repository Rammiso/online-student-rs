using Microsoft.EntityFrameworkCore;
using OnlineSrs.Api.Data;
using OnlineSrs.Api.Data.Entities;
using OnlineSrs.Api.Dtos;
using OnlineSrs.Api.Infrastructure.Errors;
using OnlineSrs.Api.Infrastructure.Files;
using OnlineSrs.Api.Infrastructure.Security;
using OnlineSrs.Api.Rules;

namespace OnlineSrs.Api.Services;

public sealed record UploadResult(ApplicationDocumentResponse Document, bool Created);

public sealed record DocumentFile(Stream Content, string ContentType, string DownloadName);

public interface IDocumentService
{
    Task<UploadResult> UploadAsync(int applicationId, short documentTypeId, string fileName, long length, Stream content, CancellationToken ct);
    Task<DocumentFile> GetFileAsync(int applicationId, int documentId, CancellationToken ct);
}

public sealed class DocumentService(
    AppDbContext db, ApplicationAccess access, ICurrentUser currentUser, IFileStorage storage, TimeProvider clock) : IDocumentService
{
    public async Task<UploadResult> UploadAsync(
        int applicationId, short documentTypeId, string fileName, long length, Stream content, CancellationToken ct)
    {
        // 1. The application belongs to the caller.
        var app = await access.Owned().Include(a => a.Intake)
            .SingleOrDefaultAsync(a => a.ApplicationId == applicationId, ct) ?? throw ApplicationNotFound();

        // 2. Only Draft or Returned for Correction can be changed (BR-05).
        if (!EditableStatusPolicy.CanEdit(app.StatusId))
        {
            throw new AppException(StatusCodes.Status409Conflict, "BR-05",
                "This application has been submitted and is locked. Documents can be changed only while it is a draft or returned for correction.");
        }

        // 3. The program asks for this document type.
        var requirement = await db.ProgramRequirements.Where(r => r.ProgramId == app.Intake.ProgramId && r.DocumentTypeId == documentTypeId)
            .Select(r => r.DocumentType.DocumentName).SingleOrDefaultAsync(ct);
        if (requirement is null)
        {
            throw new AppException(StatusCodes.Status422UnprocessableEntity, "BR-04",
                "This document type is not required for the program of this application.");
        }

        // 4 and 5. Extension, size and content.
        var header = new byte[FileUploadPolicy.HeaderLength];
        var read = await ReadHeaderAsync(content, header, ct);
        if (FileUploadPolicy.Check(fileName, length, header.AsSpan(0, read)) is { } problem)
        {
            throw new AppException(StatusCodes.Status422UnprocessableEntity, problem.Code, problem.Message);
        }

        var extension = FileUploadPolicy.NormalizeExtension(fileName)!;
        var storedPath = await storage.SaveAsync(applicationId, extension, content, ct);

        var existing = await db.ApplicationDocuments
            .SingleOrDefaultAsync(d => d.ApplicationId == applicationId && d.DocumentTypeId == documentTypeId, ct);
        var oldPath = existing?.StoredFilePath;
        var created = existing is null;

        var document = existing ?? new ApplicationDocument { ApplicationId = applicationId, DocumentTypeId = documentTypeId };
        document.OriginalFileName = Path.GetFileName(fileName).Length > 255 ? Path.GetFileName(fileName)[^255..] : Path.GetFileName(fileName);
        document.StoredFilePath = storedPath;
        document.FileExtension = extension;
        document.FileSizeKb = FileUploadPolicy.SizeKb(length);
        document.UploadedAt = clock.GetUtcNow().UtcDateTime;
        // A new or replaced file has not been checked yet.
        document.VerificationStatus = "Pending";
        document.ReviewNote = null;
        document.VerifiedBy = null;
        document.VerifiedAt = null;
        if (created)
        {
            db.ApplicationDocuments.Add(document);
        }

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (Exception)
        {
            storage.Delete(storedPath); // do not leave an orphan file behind
            throw;
        }

        if (oldPath is not null)
        {
            storage.Delete(oldPath);
        }

        return new UploadResult(new ApplicationDocumentResponse(document.DocumentId, document.DocumentTypeId, requirement,
            document.OriginalFileName, document.FileSizeKb, document.UploadedAt, document.VerificationStatus,
            document.ReviewNote, false), created);
    }

    public async Task<DocumentFile> GetFileAsync(int applicationId, int documentId, CancellationToken ct)
    {
        // The owner, or a registrar. A registrar sees every application except drafts, like the review queue.
        var applications = currentUser.Role == RoleNames.RegistrarOfficer
            ? db.Applications.Where(a => a.StatusId != StatusIds.Draft)
            : access.Owned();

        var document = await applications.Where(a => a.ApplicationId == applicationId)
            .SelectMany(a => db.ApplicationDocuments.Where(d => d.ApplicationId == a.ApplicationId && d.DocumentId == documentId))
            .AsNoTracking().SingleOrDefaultAsync(ct)
            ?? throw new AppException(StatusCodes.Status404NotFound, ErrorCodes.NotFound, "Document not found.");

        Stream stream;
        try
        {
            stream = storage.OpenRead(document.StoredFilePath);
        }
        catch (FileNotFoundException)
        {
            throw new AppException(StatusCodes.Status404NotFound, ErrorCodes.NotFound, "The file is no longer available.");
        }

        var contentType = document.FileExtension switch { "pdf" => "application/pdf", "png" => "image/png", _ => "image/jpeg" };
        return new DocumentFile(stream, contentType, document.OriginalFileName);
    }

    private static async Task<int> ReadHeaderAsync(Stream content, byte[] buffer, CancellationToken ct)
    {
        var total = 0;
        while (total < buffer.Length)
        {
            var n = await content.ReadAsync(buffer.AsMemory(total), ct);
            if (n == 0)
            {
                break;
            }

            total += n;
        }

        if (content.CanSeek)
        {
            content.Position = 0;
        }

        return total;
    }

    private static AppException ApplicationNotFound() =>
        new(StatusCodes.Status404NotFound, ErrorCodes.NotFound, "No application was found.");
}
