using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineSrs.Api.Data.Entities;
using OnlineSrs.Api.Dtos;
using OnlineSrs.Api.Services;

namespace OnlineSrs.Api.Controllers;

[ApiController]
[Route("api/notifications")]
[Authorize(Roles = RoleNames.Applicant)]
public class NotificationsController(INotificationService notifications) : ControllerBase
{
    /// <summary>Lists the applicant's notifications, newest first (US-11).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<NotificationResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<NotificationResponse>>> List([FromQuery] bool unreadOnly, CancellationToken ct) =>
        Ok(await notifications.ListAsync(unreadOnly, ct));

    /// <summary>The number on the bell icon.</summary>
    [HttpGet("unread-count")]
    [ProducesResponseType(typeof(UnreadCountResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<UnreadCountResponse>> UnreadCount(CancellationToken ct) =>
        Ok(new UnreadCountResponse(await notifications.UnreadCountAsync(ct)));

    /// <summary>Marks one notification as read.</summary>
    /// <response code="404">The notification does not exist or belongs to another applicant.</response>
    [HttpPost("{notificationId:int}/read")]
    [ProducesResponseType(typeof(NotificationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<NotificationResponse>> MarkRead(int notificationId, CancellationToken ct) =>
        Ok(await notifications.MarkReadAsync(notificationId, ct));
}
