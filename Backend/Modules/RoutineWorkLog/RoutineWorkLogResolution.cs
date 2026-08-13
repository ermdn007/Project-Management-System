using Backend.Modules.Auth;

namespace Backend.Modules.RoutineWorkLog;

public class RoutineWorkLogResolution
{
    public int Id { get; set; }
    public int RoutineWorkLogId { get; set; }
    public RoutineWorkLog? RoutineWorkLog { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public bool IsResolved { get; set; } = false;
    public string? Report { get; set; }
    public DateTime? ResolvedAt { get; set; }
}
