using Backend.Data;

namespace Backend.Modules.ActivityLog;

public class ActivityLogService(AppDbContext db)
{
    public void Log(int userId, string message, ActivityCategory category, int? taskId = null)
    {
        db.ActivityLogs.Add(new ActivityLog { UserId = userId, Message = message, Category = category, TaskItemId = taskId });
    }
}
