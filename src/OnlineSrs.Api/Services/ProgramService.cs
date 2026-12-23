using Microsoft.EntityFrameworkCore;
using OnlineSrs.Api.Data;
using OnlineSrs.Api.Data.Entities;
using OnlineSrs.Api.Dtos;
using OnlineSrs.Api.Infrastructure.Errors;

namespace OnlineSrs.Api.Services;

public interface IProgramService
{
    Task<IReadOnlyList<ProgramResponse>> ListAsync(CancellationToken ct);
    Task<ProgramResponse> GetAsync(int programId, CancellationToken ct);
    Task<ProgramResponse> CreateAsync(ProgramRequest request, CancellationToken ct);
    Task<ProgramResponse> UpdateAsync(int programId, ProgramRequest request, CancellationToken ct);
    Task<ProgramResponse> SetRequirementsAsync(int programId, IReadOnlyCollection<short> documentTypeIds, CancellationToken ct);
    Task<ProgramResponse> SetActiveAsync(int programId, bool isActive, CancellationToken ct);
}

public sealed class ProgramService(AppDbContext db) : IProgramService
{
    public async Task<IReadOnlyList<ProgramResponse>> ListAsync(CancellationToken ct)
    {
        var programs = await db.Programs.AsNoTracking().Include(p => p.Department)
            .OrderBy(p => p.ProgramName).ToListAsync(ct);
        var requirements = await RequirementsAsync(programs.Select(p => p.ProgramId).ToList(), ct);
        return programs.Select(p => ToResponse(p, requirements)).ToList();
    }

    public async Task<ProgramResponse> GetAsync(int programId, CancellationToken ct)
    {
        var program = await db.Programs.AsNoTracking().Include(p => p.Department)
            .SingleOrDefaultAsync(p => p.ProgramId == programId, ct) ?? throw NotFound();
        return ToResponse(program, await RequirementsAsync([programId], ct));
    }

    public async Task<ProgramResponse> CreateAsync(ProgramRequest request, CancellationToken ct)
    {
        await EnsureDepartmentExists(request.DepartmentId!.Value, ct);
        var name = request.ProgramName!.Trim();
        if (await db.Programs.AnyAsync(p => p.ProgramName == name, ct))
        {
            throw Duplicate();
        }

        var program = new AcademicProgram();
        Apply(program, request, name);
        db.Programs.Add(program);
        await SaveAsync(ct);
        return await GetAsync(program.ProgramId, ct);
    }

    public async Task<ProgramResponse> UpdateAsync(int programId, ProgramRequest request, CancellationToken ct)
    {
        var program = await db.Programs.SingleOrDefaultAsync(p => p.ProgramId == programId, ct) ?? throw NotFound();
        await EnsureDepartmentExists(request.DepartmentId!.Value, ct);
        var name = request.ProgramName!.Trim();
        if (await db.Programs.AnyAsync(p => p.ProgramName == name && p.ProgramId != programId, ct))
        {
            throw Duplicate();
        }

        Apply(program, request, name);
        await SaveAsync(ct);
        return await GetAsync(programId, ct);
    }

    public async Task<ProgramResponse> SetRequirementsAsync(
        int programId, IReadOnlyCollection<short> documentTypeIds, CancellationToken ct)
    {
        var program = await db.Programs.SingleOrDefaultAsync(p => p.ProgramId == programId, ct) ?? throw NotFound();
        var wanted = documentTypeIds.Distinct().ToHashSet();

        var known = await db.DocumentTypes.Where(d => wanted.Contains(d.DocumentTypeId))
            .Select(d => d.DocumentTypeId).ToListAsync(ct);
        var unknown = wanted.Except(known).Order().ToList();
        if (unknown.Count > 0)
        {
            throw new AppException(StatusCodes.Status422UnprocessableEntity, "BR-04",
                $"Unknown document type id(s): {string.Join(", ", unknown)}.");
        }

        // Replace the whole set: remove what is no longer wanted, add what is new.
        var current = await db.ProgramRequirements.Where(r => r.ProgramId == programId).ToListAsync(ct);
        db.ProgramRequirements.RemoveRange(current.Where(r => !wanted.Contains(r.DocumentTypeId)));
        var existing = current.Select(r => r.DocumentTypeId).ToHashSet();
        db.ProgramRequirements.AddRange(wanted.Where(id => !existing.Contains(id))
            .Select(id => new ProgramRequirement { ProgramId = program.ProgramId, DocumentTypeId = id }));
        await db.SaveChangesAsync(ct);

        return await GetAsync(programId, ct);
    }

    public async Task<ProgramResponse> SetActiveAsync(int programId, bool isActive, CancellationToken ct)
    {
        // Only the flag changes. Applications of the program are left as they are (US-18).
        var program = await db.Programs.SingleOrDefaultAsync(p => p.ProgramId == programId, ct) ?? throw NotFound();
        program.IsActive = isActive;
        await db.SaveChangesAsync(ct);
        return await GetAsync(programId, ct);
    }

    private static void Apply(AcademicProgram program, ProgramRequest request, string name)
    {
        program.DepartmentId = request.DepartmentId!.Value;
        program.ProgramName = name;
        program.DurationYears = (byte)request.DurationYears!.Value;
        program.MinGrade12Result = request.MinGrade12Result!.Value;
    }

    private async Task SaveAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (DuplicateCheck.IsUniqueViolation(ex, "UX_Program_ProgramName"))
        {
            throw Duplicate();
        }
    }

    private async Task EnsureDepartmentExists(short departmentId, CancellationToken ct)
    {
        if (!await db.Departments.AnyAsync(d => d.DepartmentId == departmentId, ct))
        {
            throw new AppException(StatusCodes.Status404NotFound, ErrorCodes.NotFound, "Department not found.");
        }
    }

    private async Task<ILookup<int, DocumentTypeResponse>> RequirementsAsync(IReadOnlyCollection<int> programIds, CancellationToken ct)
    {
        var rows = await db.ProgramRequirements.AsNoTracking()
            .Where(r => programIds.Contains(r.ProgramId))
            .OrderBy(r => r.DocumentTypeId)
            .Select(r => new { r.ProgramId, Doc = new DocumentTypeResponse(r.DocumentType.DocumentTypeId, r.DocumentType.DocumentName) })
            .ToListAsync(ct);
        return rows.ToLookup(r => r.ProgramId, r => r.Doc);
    }

    private static ProgramResponse ToResponse(AcademicProgram p, ILookup<int, DocumentTypeResponse> requirements) =>
        new(p.ProgramId, p.DepartmentId, p.Department.DepartmentName, p.ProgramName, p.DurationYears,
            p.MinGrade12Result, p.IsActive, requirements[p.ProgramId].ToList());

    private static AppException NotFound() => new(StatusCodes.Status404NotFound, ErrorCodes.NotFound, "Program not found.");

    private static AppException Duplicate() =>
        new(StatusCodes.Status409Conflict, ErrorCodes.Conflict, "A program with this name already exists.");
}
