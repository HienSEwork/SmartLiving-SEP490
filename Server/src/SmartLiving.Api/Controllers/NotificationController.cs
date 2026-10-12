using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Extensions;
using SmartLiving.BLL.Constants;
using SmartLiving.BLL.DTOs.Common;
using SmartLiving.BLL.DTOs.Notifications;
using SmartLiving.BLL.Services.Interfaces;

namespace SmartLiving.Api.Controllers;

/// <summary>FE-19 Notification of the signed-in user (UC-88 … UC-91, owner: AnNCH).</summary>
[ApiController]
[Route("api/v1/notifications")]
[Authorize]
[Produces("application/json")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
public sealed class NotificationController(INotificationService notificationService) : ControllerBase
{
    /// <summary>UC-88 View Notifications, newest first.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<NotificationResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List([FromQuery] bool unreadOnly, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await notificationService.ListForUserAsync(User.GetUserId(), unreadOnly, cancellationToken)));

    /// <summary>Unread count for the notification bell.</summary>
    [HttpGet("unread-count")]
    [ProducesResponseType(typeof(ApiResponse<UnreadCountResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UnreadCount(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await notificationService.GetUnreadCountAsync(User.GetUserId(), cancellationToken)));

    /// <summary>UC-89 Mark Notification as Read.</summary>
    [HttpPut("{id:guid}/read")]
    [ProducesResponseType(typeof(ApiResponse<NotificationResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await notificationService.MarkReadAsync(User.GetUserId(), id, cancellationToken)));

    /// <summary>UC-89 Mark every notification as read.</summary>
    [HttpPut("read-all")]
    [ProducesResponseType(typeof(ApiResponse<MarkAllReadResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkAllRead(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await notificationService.MarkAllReadAsync(User.GetUserId(), cancellationToken)));

    /// <summary>UC-90 channels of every notification type.</summary>
    [HttpGet("preferences")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<NotificationPreferenceResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPreferences(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await notificationService.GetPreferencesAsync(User.GetUserId(), cancellationToken)));

    /// <summary>UC-90 Configure Notification Preferences.</summary>
    [HttpPut("preferences")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<NotificationPreferenceResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdatePreferences(UpdateNotificationPreferencesRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await notificationService.UpdatePreferencesAsync(User.GetUserId(), request, cancellationToken),
            "Your notification preferences have been saved."));

    /// <summary>UC-91 Publish Building Announcement to the current residents of one of your Mini-Houses.</summary>
    [HttpPost("announcements")]
    [Authorize(Roles = AppRoles.Owner)]
    [ProducesResponseType(typeof(ApiResponse<AnnouncementResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> PublishAnnouncement(PublishAnnouncementRequest request, CancellationToken cancellationToken)
    {
        var result = await notificationService.PublishAnnouncementAsync(User.GetUserId(), request, cancellationToken);
        var message = result.RecipientCount == 0
            ? "The announcement was published, but the Mini-House has no current residents to notify."
            : $"The announcement was sent to {result.RecipientCount} resident(s).";
        return StatusCode(StatusCodes.Status201Created, ApiResponse.Ok(result, message));
    }
}
