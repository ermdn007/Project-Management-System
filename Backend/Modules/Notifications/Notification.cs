using Backend.Modules.Auth;
using Backend.Modules.Tasks;

namespace Backend.Modules.Notifications;

// Drives which color/icon the bell shows for a notification — set explicitly by the
// caller at every Notify(...) call site, same convention as ActivityCategory.
public enum NotificationCategory
{
    Assignment,
    Permission,
    Create,
    Resolve,
    Expiry,
    Cancel,
}

public class Notification
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public required string Message { get; set; }
    public NotificationCategory Category { get; set; }
    public int? RelatedTaskId { get; set; }
    public TaskItem? RelatedTask { get; set; }
    public bool IsRead { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
