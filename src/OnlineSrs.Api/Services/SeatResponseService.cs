using Microsoft.EntityFrameworkCore;
using OnlineSrs.Api.Data;
using OnlineSrs.Api.Data.Entities;
using OnlineSrs.Api.Dtos;
using OnlineSrs.Api.Infrastructure.Errors;
using OnlineSrs.Api.Rules;

namespace OnlineSrs.Api.Services;

public interface ISeatResponseService
{
    Task<ApplicationDetail> AcceptAsync(int applicationId, CancellationToken ct);
    Task<ApplicationDetail> DeclineAsync(int applicationId, CancellationToken ct);
}

/// <summary>The applicant accepts or declines an approved seat (US-10). A declined seat goes to the waitlist (US-16, BR-09).</summary>
public sealed class SeatResponseService(
    AppDbContext db, ApplicationAccess access, ApplicationDetailLoader loader, ApplicationWorkflowService workflow, TimeProvider clock)
    : ISeatResponseService
{
    private const int MaxStudentIdAttempts = 10;

    public async Task<ApplicationDetail> AcceptAsync(int applicationId, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var app = await FindOwnedAsync(applicationId, ct);

        await workflow.ChangeStatusAsync(app, StatusIds.Enrolled, access.UserId, null, ct);
        db.Enrollments.Add(new Enrollment { ApplicationId = app.ApplicationId, StudentId = await NewStudentIdAsync(ct) });

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        await workflow.SendPendingEmailsAsync(ct);
        return await loader.LoadAsync(access.Owned().Where(a => a.ApplicationId == applicationId), ct);
    }

    /// <summary>
    /// Declines the seat and, in the same transaction, gives it to the applicant who has been waitlisted the longest.
    /// The Intake row is locked first, so two declines cannot promote the same person.
    /// </summary>
    public async Task<ApplicationDetail> DeclineAsync(int applicationId, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var app = await FindOwnedAsync(applicationId, ct);
        await workflow.EnsureTransitionAllowedAsync(app.StatusId, StatusIds.Declined, ct);

        var intake = (await db.Intakes.FromSqlInterpolated(
                $"SELECT * FROM Intake WITH (UPDLOCK, ROWLOCK) WHERE IntakeId = {app.IntakeId}")
            .AsNoTracking().ToListAsync(ct)).Single();

        await workflow.ChangeStatusAsync(app, StatusIds.Declined, access.UserId, null, ct);
        await db.SaveChangesAsync(ct); // the seat is free from here on

        await PromoteFromWaitlistAsync(intake.IntakeId, intake.Capacity, ct);

        await transaction.CommitAsync(ct);
        await workflow.SendPendingEmailsAsync(ct);
        return await loader.LoadAsync(access.Owned().Where(a => a.ApplicationId == applicationId), ct);
    }

    private async Task PromoteFromWaitlistAsync(int intakeId, int capacity, CancellationToken ct)
    {
        while (true)
        {
            var seatsUsed = await db.Applications.TakingASeat().CountAsync(a => a.IntakeId == intakeId, ct);
            if (!SeatCapacity.CanApprove(capacity, seatsUsed))
            {
                return;
            }

            var waitlisted = await db.Applications.AsNoTracking()
                .Where(a => a.IntakeId == intakeId && a.StatusId == StatusIds.Waitlisted && a.WaitlistedAt != null)
                .Select(a => new WaitlistOrder.Candidate(a.ApplicationId, a.WaitlistedAt!.Value)).ToListAsync(ct);
            var next = WaitlistOrder.PickNext(waitlisted);
            if (next is null)
            {
                return; // nobody waits: the seat simply becomes available (US-16 AC2)
            }

            var promoted = await db.Applications.SingleAsync(a => a.ApplicationId == next.ApplicationId, ct);
            await workflow.ChangeStatusAsync(promoted, StatusIds.Approved, null, null, ct); // ChangedBy stays empty: the system did it
            await db.SaveChangesAsync(ct);
        }
    }

    private async Task<string> NewStudentIdAsync(CancellationToken ct)
    {
        for (var attempt = 0; attempt < MaxStudentIdAttempts; attempt++)
        {
            var id = StudentIdGenerator.Generate(clock);
            if (!await db.Enrollments.AnyAsync(e => e.StudentId == id, ct))
            {
                return id;
            }
        }

        throw new InvalidOperationException("Could not generate a unique student id.");
    }

    private async Task<Application> FindOwnedAsync(int applicationId, CancellationToken ct) =>
        await access.Owned().SingleOrDefaultAsync(a => a.ApplicationId == applicationId, ct)
            ?? throw new AppException(StatusCodes.Status404NotFound, ErrorCodes.NotFound, "No application was found.");
}
