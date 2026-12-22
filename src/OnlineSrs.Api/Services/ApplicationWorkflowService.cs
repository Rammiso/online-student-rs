using Microsoft.EntityFrameworkCore;
using OnlineSrs.Api.Data;
using OnlineSrs.Api.Data.Entities;
using OnlineSrs.Api.Events;
using OnlineSrs.Api.Infrastructure.Errors;
using OnlineSrs.Api.Rules;

namespace OnlineSrs.Api.Services;

/// <summary>
/// The only code that changes <see cref="Application.StatusId"/>. It reads the StatusTransition table and refuses any
/// move that is not listed (BR-07), requires a note for Returned and Rejected (BR-08), and raises the status-changed
/// event. It does not save: the caller saves inside its transaction and then calls
/// <see cref="StatusChangedHandler.SendPendingEmailsAsync"/>.
/// </summary>
public sealed class ApplicationWorkflowService(AppDbContext db, StatusChangedHandler handler)
{
    public async Task EnsureTransitionAllowedAsync(byte from, byte to, CancellationToken ct)
    {
        if (!await db.StatusTransitions.AnyAsync(t => t.FromStatusId == from && t.ToStatusId == to, ct))
        {
            var names = await db.ApplicationStatuses.Where(s => s.StatusId == from || s.StatusId == to)
                .ToDictionaryAsync(s => s.StatusId, s => s.StatusName, ct);
            throw new AppException(StatusCodes.Status409Conflict, "BR-07",
                $"An application cannot move from {names.GetValueOrDefault(from, from.ToString())} to {names.GetValueOrDefault(to, to.ToString())}.");
        }
    }

    public async Task ChangeStatusAsync(Application application, byte toStatusId, int? changedByUserId, string? note, CancellationToken ct)
    {
        var from = application.StatusId;
        await EnsureTransitionAllowedAsync(from, toStatusId, ct);

        if (TransitionRules.RequiresNote(toStatusId) && !TransitionRules.HasNote(note))
        {
            throw new AppException(StatusCodes.Status422UnprocessableEntity, "BR-08",
                toStatusId == StatusIds.Rejected
                    ? "A written reason is required to reject an application."
                    : "A note is required to return an application for correction.");
        }

        var statusName = await db.ApplicationStatuses.Where(s => s.StatusId == toStatusId)
            .Select(s => s.StatusName).SingleAsync(ct);

        application.StatusId = toStatusId;

        await handler.HandleAsync(new ApplicationStatusChanged(
            application.ApplicationId, application.TrackingNumber, application.ApplicantId,
            from, toStatusId, statusName, changedByUserId, note?.Trim()), ct);
    }

    public Task SendPendingEmailsAsync(CancellationToken ct) => handler.SendPendingEmailsAsync(ct);
}
