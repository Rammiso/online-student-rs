using Microsoft.EntityFrameworkCore;
using OnlineSrs.Api.Data;
using OnlineSrs.Api.Data.Entities;
using OnlineSrs.Api.Events;
using OnlineSrs.Api.Infrastructure.Email;

namespace OnlineSrs.Api.Services;

/// <summary>
/// Handles <see cref="ApplicationStatusChanged"/> (US-11 AC1). It adds the history row and the in-app notification
/// to the caller's unit of work, so they are saved in the same transaction as the status. After the commit,
/// <see cref="SendPendingEmailsAsync"/> sends the emails. A failed email is recorded and never undoes the status change.
/// </summary>
public sealed class StatusChangedHandler(
    AppDbContext db, IEmailSender email, TimeProvider clock, ILogger<StatusChangedHandler> logger)
{
    private const int MaxNoteInMessage = 200;

    private sealed record PendingEmail(Notification Notification, string ToAddress, string Subject, string Body);

    private readonly List<PendingEmail> _pending = [];

    public async Task HandleAsync(ApplicationStatusChanged change, CancellationToken ct)
    {
        var history = new ApplicationStatusHistory
        {
            ApplicationId = change.ApplicationId,
            FromStatusId = change.FromStatusId,
            ToStatusId = change.ToStatusId,
            ChangedBy = change.ChangedBy,
            ChangedAt = clock.GetUtcNow().UtcDateTime,
            Note = change.Note
        };
        db.ApplicationStatusHistories.Add(history);

        var message = $"Your application {change.TrackingNumber} is now {change.ToStatusName}.";
        if (!string.IsNullOrWhiteSpace(change.Note))
        {
            var note = change.Note.Trim();
            message += $" Note: {(note.Length > MaxNoteInMessage ? note[..MaxNoteInMessage] + "..." : note)}";
        }

        var notification = new Notification { History = history, Message = message, EmailStatus = "Pending" };
        db.Notifications.Add(notification);

        var address = await db.UserAccounts.Where(u => u.UserId == change.ApplicantId).Select(u => u.Email).SingleAsync(ct);
        _pending.Add(new PendingEmail(notification, address,
            $"Application {change.TrackingNumber}: {change.ToStatusName}", message));
    }

    /// <summary>Call after the transaction has committed. Never throws for a mail problem.</summary>
    public async Task SendPendingEmailsAsync(CancellationToken ct)
    {
        var batch = _pending.ToList();
        _pending.Clear();

        foreach (var item in batch)
        {
            try
            {
                await email.SendAsync(item.ToAddress, item.Subject, item.Body, ct);
                item.Notification.EmailStatus = "Sent";
                item.Notification.EmailSentAt = clock.GetUtcNow().UtcDateTime;
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Email for notification {NotificationId} could not be sent.", item.Notification.NotificationId);
                item.Notification.EmailStatus = "Failed";
                item.Notification.EmailError = ex.Message.Length > 300 ? ex.Message[..300] : ex.Message;
            }
        }

        if (batch.Count > 0)
        {
            await db.SaveChangesAsync(CancellationToken.None);
        }
    }
}
