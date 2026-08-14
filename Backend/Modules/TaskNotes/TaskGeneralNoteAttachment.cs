using Backend.Modules.Auth;

namespace Backend.Modules.TaskNotes;

public class TaskGeneralNoteAttachment
{
    public int Id { get; set; }
    public int TaskGeneralNoteId { get; set; }
    public TaskGeneralNote? TaskGeneralNote { get; set; }
    public required string FileName { get; set; }
    public required string StoredFileName { get; set; }
    public required string ContentType { get; set; }
    public long SizeBytes { get; set; }
    public int UploadedByUserId { get; set; }
    public User? UploadedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
