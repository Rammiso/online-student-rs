using Microsoft.EntityFrameworkCore;
using OnlineSrs.Api.Data;
using OnlineSrs.Api.Data.Entities;
using OnlineSrs.Api.Dtos;
using OnlineSrs.Api.Infrastructure.Errors;
using OnlineSrs.Api.Rules;

namespace OnlineSrs.Api.Services;

public interface IIntakeService
{
    Task<IReadOnlyList<IntakeResponse>> ListAsync(int? programId, CancellationToken ct);
    Task<IntakeResponse> GetAsync(int intakeId, CancellationToken ct);
    Task<IntakeResponse> CreateAsync(IntakeCreateRequest request, CancellationToken ct);
    Task<IntakeResponse> UpdateAsync(int intakeId, IntakeUpdateRequest request, CancellationToken ct);
}

public sealed class IntakeService(AppDbContext db, TimeProvider clock) : IIntakeService
{
    public async Task<IReadOnlyList<IntakeResponse>> ListAsync(int? programId, CancellationToken ct)
    {
        var rows = await Query(i => programId == null || i.ProgramId == programId).ToListAsync(ct);
        return rows.OrderByDescending(r => r.AcademicYear).ThenBy(r => r.ProgramName).Select(ToResponse).ToList();
    }

    public async Task<IntakeResponse> GetAsync(int intakeId, CancellationToken ct) =>
        ToResponse(await Query(i => i.IntakeId == intakeId).SingleOrDefaultAsync(ct) ?? throw NotFound());

    public async Task<IntakeResponse> CreateAsync(IntakeCreateRequest request, CancellationToken ct)
    {
        var programId = request.ProgramId!.Value;
        if (!await db.Programs.AnyAsync(p => p.ProgramId == programId, ct))
        {
            throw new AppException(StatusCodes.Status404NotFound, ErrorCodes.NotFound, "Program not found.");
        }

        var year = request.AcademicYear!.Trim();
        if (await db.Intakes.AnyAsync(i => i.ProgramId == programId && i.AcademicYear == year, ct))
        {
            throw Duplicate();
        }

        var intake = new Intake { ProgramId = programId };
        Apply(intake, year, request.StartDate!.Value, request.ApplicationDeadline!.Value, request.Capacity!.Value);
        db.Intakes.Add(intake);
        await SaveAsync(ct);
        return await GetAsync(intake.IntakeId, ct);
    }

    public async Task<IntakeResponse> UpdateAsync(int intakeId, IntakeUpdateRequest request, CancellationToken ct)
    {
        var intake = await db.Intakes.SingleOrDefaultAsync(i => i.IntakeId == intakeId, ct) ?? throw NotFound();

        var year = request.AcademicYear!.Trim();
        if (await db.Intakes.AnyAsync(i => i.ProgramId == intake.ProgramId && i.AcademicYear == year && i.IntakeId != intakeId, ct))
        {
            throw Duplicate();
        }

        var seatsUsed = await db.Applications.TakingASeat().CountAsync(a => a.IntakeId == intakeId, ct);
        if (!IntakePolicy.CanSetCapacity(request.Capacity!.Value, seatsUsed))
        {
            throw new AppException(StatusCodes.Status422UnprocessableEntity, "BR-03",
                $"Capacity cannot be lower than the {seatsUsed} approved and enrolled applicant(s).");
        }

        Apply(intake, year, request.StartDate!.Value, request.ApplicationDeadline!.Value, request.Capacity!.Value);
        await SaveAsync(ct);
        return await GetAsync(intakeId, ct);
    }

    private static void Apply(Intake intake, string year, DateOnly start, DateOnly deadline, int capacity)
    {
        intake.AcademicYear = year;
        intake.StartDate = start;
        intake.ApplicationDeadline = deadline;
        intake.Capacity = (short)capacity;
    }

    private async Task SaveAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (DuplicateCheck.IsUniqueViolation(ex, "UX_Intake_Program_AcademicYear"))
        {
            throw Duplicate();
        }
    }

    private sealed record Row(int IntakeId, int ProgramId, string ProgramName, string AcademicYear,
        DateOnly StartDate, DateOnly ApplicationDeadline, int Capacity, int SeatsUsed);

    // The filter is applied before the projection: EF cannot add a Where after a projection that contains a subquery.
    private IQueryable<Row> Query(System.Linq.Expressions.Expression<Func<Intake, bool>> filter) =>
        db.Intakes.AsNoTracking().Where(filter).Select(i => new Row(
            i.IntakeId, i.ProgramId, i.Program.ProgramName, i.AcademicYear, i.StartDate, i.ApplicationDeadline, i.Capacity,
            db.Applications.Count(a => a.IntakeId == i.IntakeId
                                       && (a.StatusId == StatusIds.Approved || a.StatusId == StatusIds.Enrolled))));

    private IntakeResponse ToResponse(Row r) =>
        new(r.IntakeId, r.ProgramId, r.ProgramName, r.AcademicYear, r.StartDate, r.ApplicationDeadline, r.Capacity,
            r.SeatsUsed, IntakeAvailability.SeatsLeft(r.Capacity, r.SeatsUsed),
            IntakeAvailability.IsOpen(r.ApplicationDeadline, IntakeAvailability.TodayUtc(clock)));

    private static AppException NotFound() => new(StatusCodes.Status404NotFound, ErrorCodes.NotFound, "Intake not found.");

    private static AppException Duplicate() =>
        new(StatusCodes.Status409Conflict, ErrorCodes.Conflict, "This program already has an intake for this academic year.");
}
