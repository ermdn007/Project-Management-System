using Backend.Modules.Auth;
using Backend.Modules.Tasks;

namespace Backend.Modules.ActivityLog;

// Drives which icon/color the frontend shows for an entry — set explicitly by the
// caller at every Log(...) call site so it always matches what actually happened,
// rather than being guessed from the message text.
public enum ActivityCategory
{
    Create,
    Edit,
    Rename,
    Status,
    Delete,
    Resolve,
    Import,
    Export,
}

public class ActivityLog
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public required string Message { get; set; }
    public ActivityCategory Category { get; set; }
    public int? TaskItemId { get; set; }
    public TaskItem? TaskItem { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
