using Backend.Data;
using Backend.Modules.Auth;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.Notifications;

public class NotificationService(AppDbContext db)
{
    public void Notify(int userId, string message, NotificationCategory category, int? relatedTaskId = null)
    {
        db.Notifications.Add(new Notification { UserId = userId, Message = message, Category = category, RelatedTaskId = relatedTaskId });
    }

    public void NotifyMany(IEnumerable<int> userIds, string message, NotificationCategory category, int? relatedTaskId = null)
    {
        foreach (var userId in userIds.Distinct())
        {
            Notify(userId, message, category, relatedTaskId);
        }
    }

    public async Task NotifyAdminsAsync(string message, NotificationCategory category, int? relatedTaskId, int excludeUserId)
    {
        var adminIds = await db.Users
            .Where(u => u.Role == Role.Admin && u.Id != excludeUserId)
            .Select(u => u.Id)
            .ToListAsync();

        NotifyMany(adminIds, message, category, relatedTaskId);
    }
}
