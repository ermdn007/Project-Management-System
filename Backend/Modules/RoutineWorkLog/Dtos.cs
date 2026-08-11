using Backend.Modules.TaskNotes;
using Backend.Modules.Tasks;
using Backend.Modules.Users;

namespace Backend.Modules.RoutineWorkLog;

public record CreateWorkLogRequest(string Note, string? Description = null, List<int>? AssigneeUserIds = null);

public record UpdateWorkLogRequest(string Note, string? Description, List<int>? AssigneeUserIds = null);

public record SetMyLogResolutionRequest(bool IsResolved, string? Report = null);

public record ForceResolveLogRequest(bool IsResolved, string? Report = null);

public record WorkLogResponse(
    int Id,
    string Note,
    string? Description,
    bool IsResolved,
    string? ResultNote,
    DateTime CreatedAt,
    DateTime? ResolvedAt,
    int? CreatedByUserId,
    string? CreatedByName,
    int? ResolvedByUserId,
    string? ResolvedByName,
    DateTime? ReopenedAt,
    int? ReopenedByUserId,
    string? ReopenedByName,
    List<UserSummary> Assignees,
    List<ResolutionEntryResponse> Resolutions,
    List<TaskNoteResponse> Notes
);
