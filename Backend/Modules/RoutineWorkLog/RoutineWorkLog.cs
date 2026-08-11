using Backend.Modules.Auth;
using Backend.Modules.TaskNotes;
using Backend.Modules.Tasks;

namespace Backend.Modules.RoutineWorkLog;

public class RoutineWorkLog
{
    public int Id { get; set; }
    public int TaskItemId { get; set; }
    public TaskItem? TaskItem { get; set; }
    public required string Note { get; set; }
    public string? Description { get; set; }
    public bool IsResolved { get; set; } = false;
    public string? ResultNote { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAt { get; set; }
    public int? CreatedByUserId { get; set; }
    public User? CreatedBy { get; set; }
    public int? ResolvedByUserId { get; set; }
    public User? ResolvedBy { get; set; }
    public DateTime? ReopenedAt { get; set; }
    public int? ReopenedByUserId { get; set; }
    public User? ReopenedBy { get; set; }
    public DateTime? DeletedAt { get; set; }
    public int? DeletedByUserId { get; set; }
    public User? DeletedBy { get; set; }
    public ICollection<User> Assignees { get; set; } = new List<User>();
    public ICollection<RoutineWorkLogResolution> Resolutions { get; set; } = new List<RoutineWorkLogResolution>();
    public ICollection<TaskNote> Notes { get; set; } = new List<TaskNote>();
}
