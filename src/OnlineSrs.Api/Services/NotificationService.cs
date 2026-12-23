using Microsoft.EntityFrameworkCore;
using OnlineSrs.Api.Data;
using OnlineSrs.Api.Dtos;
using OnlineSrs.Api.Infrastructure.Errors;
using OnlineSrs.Api.Infrastructure.Security;

namespace OnlineSrs.Api.Services;

public interface INotificationService
{
    Task<IReadOnlyList<NotificationResponse>> ListAsync(bool unreadOnly, CancellationToken ct);
    Task<int> UnreadCountAsync(CancellationToken ct);
    Task<NotificationResponse> MarkReadAsync(int notificationId, CancellationToken ct);
}

/// <summary>In-app notifications (US-11). Every query is limited to the applications of the signed-in applicant.</summary>
public sealed class NotificationService(AppDbContext db, ICurrentUser currentUser) : INotificationService
{
    private IQueryable<Data.Entities.Notification> Mine() =>
        db.Notifications.Where(n => n.History.Application.ApplicantId == currentUser.UserId);

    public async Task<IReadOnlyList<NotificationResponse>> ListAsync(bool unreadOnly, CancellationToken ct) =>
        await Mine().AsNoTracking().Where(n => !unreadOnly || !n.IsRead)
            .OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.NotificationId)
            .Select(n => new NotificationResponse(n.NotificationId, n.History.ApplicationId, n.History.Application.TrackingNumber,
                n.Message, n.IsRead, n.CreatedAt, n.EmailStatus))
            .ToListAsync(ct);

    public Task<int> UnreadCountAsync(CancellationToken ct) => Mine().CountAsync(n => !n.IsRead, ct);

    public async Task<NotificationResponse> MarkReadAsync(int notificationId, CancellationToken ct)
    {
        var notification = await Mine().Include(n => n.History).ThenInclude(h => h.Application)
            .SingleOrDefaultAsync(n => n.NotificationId == notificationId, ct)
            ?? throw new AppException(StatusCodes.Status404NotFound, ErrorCodes.NotFound, "Notification not found.");

        notification.IsRead = true;
        await db.SaveChangesAsync(ct);

        return new NotificationResponse(notification.NotificationId, notification.History.ApplicationId,
            notification.History.Application.TrackingNumber, notification.Message, true, notification.CreatedAt, notification.EmailStatus);
    }
}
