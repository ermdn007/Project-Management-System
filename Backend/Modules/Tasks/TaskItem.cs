using Backend.Modules.Auth;

namespace Backend.Modules.Tasks;

public class TaskItem
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public int StatusId { get; set; }
    public Status? Status { get; set; }
    public Priority Priority { get; set; } = Priority.Orta;
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<User> Assignees { get; set; } = new List<User>();
    // "Is this person an editor" — visibility/general-edit checks read this. The tier
    // (Tam Yetki vs Çalışma Yetkisi, scoped to this task) lives in EditorGrants instead;
    // the two are kept in sync whenever editors are set.
    public ICollection<User> Editors { get; set; } = new List<User>();
    public ICollection<TaskEditorGrant> EditorGrants { get; set; } = new List<TaskEditorGrant>();
    public int? CreatedByUserId { get; set; }
    public User? CreatedBy { get; set; }
    public int? ParentTaskId { get; set; }
    public TaskItem? ParentTask { get; set; }
    public ICollection<TaskItem> SubTasks { get; set; } = new List<TaskItem>();
    public bool IsRoutine { get; set; } = false;
    public string? CustomTableName { get; set; }
    // Sadece Admin işaretleyebilir: doğruysa görev/proje sadece oluşturan, atananlar ve
    // yetkilendirilenler (Editors) tarafından görülebilir — herkese açık değildir.
    public bool IsPrivate { get; set; } = false;
    public int? RequesterUserId { get; set; }
    public User? Requester { get; set; }
    public string? Description { get; set; }
    public string? DutyDescription { get; set; }
    public DateTime? DeletedAt { get; set; }
    public int? DeletedByUserId { get; set; }
    public User? DeletedBy { get; set; }
    public bool IsResolved { get; set; } = false;
    public string? ResultNote { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public int? ResolvedByUserId { get; set; }
    public User? ResolvedBy { get; set; }
    public DateTime? ReopenedAt { get; set; }
    public int? ReopenedByUserId { get; set; }
    public User? ReopenedBy { get; set; }
    public ICollection<TaskResolution> Resolutions { get; set; } = new List<TaskResolution>();
}
