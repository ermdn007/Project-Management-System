using Backend.Data;
using Backend.Modules.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.Notifications;

[ApiController]
[Authorize]
[Route("api/notifications")]
public class NotificationsController(AppDbContext db, ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<NotificationResponse>>> GetAll()
    {
        var notifications = await db.Notifications
            .Where(n => n.UserId == currentUser.UserId)
            .OrderByDescending(n => n.CreatedAt)
            .Take(50)
            .ToListAsync();

        return Ok(notifications.Select(ToResponse).ToList());
    }

    [HttpGet("unread-count")]
    public async Task<ActionResult<int>> GetUnreadCount()
    {
        var count = await db.Notifications.CountAsync(n => n.UserId == currentUser.UserId && !n.IsRead);
        return Ok(count);
    }

    [HttpPost("mark-read")]
    public async Task<IActionResult> MarkAllRead()
    {
        var unread = await db.Notifications
            .Where(n => n.UserId == currentUser.UserId && !n.IsRead)
            .ToListAsync();

        foreach (var notification in unread)
        {
            notification.IsRead = true;
        }

        await db.SaveChangesAsync();
        return NoContent();
    }

    private static NotificationResponse ToResponse(Notification n) => new(
        n.Id,
        n.Message,
        n.Category,
        n.RelatedTaskId,
        n.IsRead,
        n.CreatedAt
    );
}
