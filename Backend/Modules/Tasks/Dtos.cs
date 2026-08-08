using Backend.Modules.Users;

namespace Backend.Modules.Tasks;

public record CreateTaskRequest(
    string Title,
    int StatusId,
    Priority Priority,
    DateOnly? StartDate,
    DateOnly? EndDate,
    List<int> AssigneeUserIds,
    int? ParentTaskId = null,
    bool IsRoutine = false,
    string? Description = null,
    string? DutyDescription = null
);

public record UpdateTaskRequest(
    string Title,
    int StatusId,
    Priority Priority,
    DateOnly? StartDate,
    DateOnly? EndDate,
    List<int> AssigneeUserIds,
    int? RequesterUserId = null,
    string? Description = null,
    string? DutyDescription = null
);

public record StatusResponse(int Id, string Name, int Order, string? Color);

public record ResolutionEntryResponse(
    int UserId,
    string UserName,
    bool IsResolved,
    string? Report,
    DateTime? ResolvedAt
);

public record TaskResponse(
    int Id,
    string Title,
    StatusResponse Status,
    Priority Priority,
    DateOnly? StartDate,
    DateOnly? EndDate,
    List<UserSummary> Assignees,
    DateTime CreatedAt,
    int? CreatedByUserId,
    int? ParentTaskId,
    bool IsRoutine,
    UserSummary? Requester,
    string? Description,
    string? DutyDescription,
    List<UserSummary> Editors,
    bool IsResolved,
    string? ResultNote,
    DateTime? ResolvedAt,
    UserSummary? ResolvedBy,
    DateTime? ReopenedAt,
    UserSummary? ReopenedBy,
    List<ResolutionEntryResponse> Resolutions
);

public record SetTaskEditorsRequest(List<int> EditorUserIds);

public record SetMyResolutionRequest(bool IsResolved, string? Report = null);

public record ForceResolveRequest(bool IsResolved, string? Report = null);

public record CreateStatusRequest(string Name);

public record UpdateStatusRequest(string Name);

public record SetStatusColorRequest(string? Color);
