using Backend.Modules.Auth;
using Backend.Modules.Tasks;

namespace Backend.Modules.TaskNotes;

public class TaskGeneralNote
{
    public int Id { get; set; }
    public int TaskItemId { get; set; }
    public TaskItem? TaskItem { get; set; }
    public required string Content { get; set; }
    public int CreatedByUserId { get; set; }
    public User? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public ICollection<TaskGeneralNoteAttachment> Attachments { get; set; } = new List<TaskGeneralNoteAttachment>();
    public DateTime? DeletedAt { get; set; }
    public int? DeletedByUserId { get; set; }
    public User? DeletedBy { get; set; }
}
