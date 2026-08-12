using Backend.Modules.Auth;

namespace Backend.Modules.Tasks;

public class TaskResolution
{
    public int Id { get; set; }
    public int TaskItemId { get; set; }
    public TaskItem? TaskItem { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public bool IsResolved { get; set; } = false;
    public string? Report { get; set; }
    public DateTime? ResolvedAt { get; set; }
}
