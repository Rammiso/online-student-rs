using Microsoft.EntityFrameworkCore;
using OnlineSrs.Api.Data;
using OnlineSrs.Api.Data.Entities;
using OnlineSrs.Api.Dtos;
using OnlineSrs.Api.Infrastructure.Errors;

namespace OnlineSrs.Api.Services;

public interface IDepartmentService
{
    Task<IReadOnlyList<DepartmentResponse>> ListAsync(CancellationToken ct);
    Task<DepartmentResponse> CreateAsync(DepartmentRequest request, CancellationToken ct);
}

public sealed class DepartmentService(AppDbContext db) : IDepartmentService
{
    public async Task<IReadOnlyList<DepartmentResponse>> ListAsync(CancellationToken ct) =>
        await db.Departments.OrderBy(d => d.DepartmentName)
            .Select(d => new DepartmentResponse(d.DepartmentId, d.DepartmentName)).ToListAsync(ct);

    public async Task<DepartmentResponse> CreateAsync(DepartmentRequest request, CancellationToken ct)
    {
        var name = request.DepartmentName!.Trim();
        if (await db.Departments.AnyAsync(d => d.DepartmentName == name, ct))
        {
            throw Duplicate();
        }

        var department = new Department { DepartmentName = name };
        db.Departments.Add(department);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (DuplicateCheck.IsUniqueViolation(ex, "UX_Department_DepartmentName"))
        {
            throw Duplicate();
        }

        return new DepartmentResponse(department.DepartmentId, department.DepartmentName);
    }

    private static AppException Duplicate() =>
        new(StatusCodes.Status409Conflict, ErrorCodes.Conflict, "A department with this name already exists.");
}
