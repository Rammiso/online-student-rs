using Microsoft.EntityFrameworkCore;
using OnlineSrs.Api.Data;
using OnlineSrs.Api.Data.Entities;
using OnlineSrs.Api.Dtos;
using OnlineSrs.Api.Infrastructure.Errors;
using OnlineSrs.Api.Rules;

namespace OnlineSrs.Api.Services;

public interface ILookupService
{
    Task<IReadOnlyList<RegionResponse>> RegionsAsync(CancellationToken ct);
    Task<IReadOnlyList<ZoneResponse>> ZonesAsync(byte regionId, CancellationToken ct);
    Task<IReadOnlyList<DocumentTypeResponse>> DocumentTypesAsync(CancellationToken ct);
}

public sealed class LookupService(AppDbContext db) : ILookupService
{
    public async Task<IReadOnlyList<RegionResponse>> RegionsAsync(CancellationToken ct) =>
        await db.Regions.AsNoTracking().OrderBy(r => r.RegionName)
            .Select(r => new RegionResponse(r.RegionId, r.RegionName)).ToListAsync(ct);

    public async Task<IReadOnlyList<ZoneResponse>> ZonesAsync(byte regionId, CancellationToken ct)
    {
        if (!await db.Regions.AnyAsync(r => r.RegionId == regionId, ct))
        {
            throw new AppException(StatusCodes.Status404NotFound, ErrorCodes.NotFound, "Region not found.");
        }

        return await db.Zones.AsNoTracking().Where(z => z.RegionId == regionId).OrderBy(z => z.ZoneName)
            .Select(z => new ZoneResponse(z.ZoneId, z.ZoneName)).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<DocumentTypeResponse>> DocumentTypesAsync(CancellationToken ct) =>
        await db.DocumentTypes.AsNoTracking().OrderBy(d => d.DocumentTypeId)
            .Select(d => new DocumentTypeResponse(d.DocumentTypeId, d.DocumentName)).ToListAsync(ct);
}

public interface IApplicantProfileService
{
    Task<ProfileResponse> GetAsync(int userId, CancellationToken ct);
    Task<ProfileResponse> SaveAsync(int userId, ProfileRequest request, CancellationToken ct);
}

public sealed class ApplicantProfileService(AppDbContext db, TimeProvider clock) : IApplicantProfileService
{
    public async Task<ProfileResponse> GetAsync(int userId, CancellationToken ct)
    {
        var profile = await db.ApplicantProfiles.AsNoTracking()
            .Include(p => p.User).Include(p => p.Zone).ThenInclude(z => z.Region)
            .SingleOrDefaultAsync(p => p.UserId == userId, ct)
            ?? throw new AppException(StatusCodes.Status404NotFound, ErrorCodes.NotFound, "No profile has been saved yet.");
        return ToResponse(profile);
    }

    public async Task<ProfileResponse> SaveAsync(int userId, ProfileRequest request, CancellationToken ct)
    {
        if (!await db.Zones.AnyAsync(z => z.ZoneId == request.ZoneId!.Value, ct))
        {
            throw new AppException(StatusCodes.Status400BadRequest, ErrorCodes.ValidationFailed, "The selected zone does not exist.");
        }

        var profile = await db.ApplicantProfiles.SingleOrDefaultAsync(p => p.UserId == userId, ct);
        if (profile is null)
        {
            profile = new ApplicantProfile { UserId = userId };
            db.ApplicantProfiles.Add(profile);
        }

        profile.DateOfBirth = request.DateOfBirth!.Value;
        profile.Gender = ProfileRules.NormalizeGender(request.Gender)!;
        profile.Phone = request.Phone!.Trim();
        profile.ZoneId = request.ZoneId!.Value;
        profile.PreviousSchool = request.PreviousSchool!.Trim();
        profile.GraduationYear = (short)request.GraduationYear!.Value;
        profile.Grade12Result = request.Grade12Result!.Value;
        profile.UpdatedAt = clock.GetUtcNow().UtcDateTime;

        await db.SaveChangesAsync(ct);
        return await GetAsync(userId, ct);
    }

    private static ProfileResponse ToResponse(ApplicantProfile p) =>
        new(p.UserId, p.User.FullName, p.User.Email, p.DateOfBirth, p.Gender, p.Phone,
            p.Zone.RegionId, p.Zone.Region.RegionName, p.ZoneId, p.Zone.ZoneName,
            p.PreviousSchool, p.GraduationYear, p.Grade12Result, p.UpdatedAt);
}

public interface IProgramCatalogService
{
    Task<IReadOnlyList<OpenProgramResponse>> ListAsync(CancellationToken ct);
}

/// <summary>What an applicant sees when browsing (US-04). Inactive programs are hidden. Closed intakes are shown as closed.</summary>
public sealed class ProgramCatalogService(AppDbContext db, TimeProvider clock) : IProgramCatalogService
{
    public async Task<IReadOnlyList<OpenProgramResponse>> ListAsync(CancellationToken ct)
    {
        var rows = await db.Intakes.AsNoTracking()
            .Where(i => i.Program.IsActive)
            .Select(i => new
            {
                i.IntakeId,
                i.ProgramId,
                i.Program.ProgramName,
                DepartmentName = i.Program.Department.DepartmentName,
                i.Program.DurationYears,
                i.Program.MinGrade12Result,
                i.AcademicYear,
                i.StartDate,
                i.ApplicationDeadline,
                i.Capacity,
                SeatsUsed = db.Applications.Count(a => a.IntakeId == i.IntakeId
                    && (a.StatusId == StatusIds.Approved || a.StatusId == StatusIds.Enrolled))
            })
            .ToListAsync(ct);

        var programIds = rows.Select(r => r.ProgramId).Distinct().ToList();
        var requirements = (await db.ProgramRequirements.AsNoTracking()
                .Where(r => programIds.Contains(r.ProgramId)).OrderBy(r => r.DocumentTypeId)
                .Select(r => new { r.ProgramId, Doc = new DocumentTypeResponse(r.DocumentType.DocumentTypeId, r.DocumentType.DocumentName) })
                .ToListAsync(ct))
            .ToLookup(r => r.ProgramId, r => r.Doc);

        var today = IntakeAvailability.TodayUtc(clock);
        return rows
            .Select(r => new OpenProgramResponse(r.IntakeId, r.ProgramId, r.ProgramName, r.DepartmentName, r.DurationYears,
                r.MinGrade12Result, requirements[r.ProgramId].ToList(), r.AcademicYear, r.StartDate, r.ApplicationDeadline,
                IntakeAvailability.SeatsLeft(r.Capacity, r.SeatsUsed), IntakeAvailability.IsOpen(r.ApplicationDeadline, today)))
            .OrderByDescending(r => r.IsOpen).ThenBy(r => r.ApplicationDeadline).ThenBy(r => r.ProgramName)
            .ToList();
    }
}
