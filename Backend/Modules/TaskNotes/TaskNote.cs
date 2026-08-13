using Backend.Modules.Auth;
using Backend.Modules.RoutineWorkLog;

namespace Backend.Modules.TaskNotes;

public class TaskNote
{
    public int Id { get; set; }
    public int RoutineWorkLogId { get; set; }
    public RoutineWorkLog.RoutineWorkLog? RoutineWorkLog { get; set; }
    public required string Content { get; set; }
    public int CreatedByUserId { get; set; }
    public User? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public ICollection<TaskNoteAttachment> Attachments { get; set; } = new List<TaskNoteAttachment>();
    public DateTime? DeletedAt { get; set; }
    public int? DeletedByUserId { get; set; }
    public User? DeletedBy { get; set; }
}
