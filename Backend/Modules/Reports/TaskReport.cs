using Backend.Modules.Auth;
using Backend.Modules.Tasks;

namespace Backend.Modules.Reports;

public class TaskReport
{
    public int Id { get; set; }
    public int? TaskItemId { get; set; }
    public TaskItem? TaskItem { get; set; }
    public required string TaskTitle { get; set; }
    public bool IsRoutine { get; set; }
    public int GeneratedByUserId { get; set; }
    public User? GeneratedBy { get; set; }
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    public required string SnapshotJson { get; set; }
}
