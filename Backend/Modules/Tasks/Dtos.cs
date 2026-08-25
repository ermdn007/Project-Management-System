using Backend.Modules.Auth;
using Backend.Modules.Users;

namespace Backend.Modules.Tasks;

// Role burada sadece Role.TamYetki veya Role.CalismaYetkisi olabilir — bu görev/proje
// için verilen yetki seviyesi, kullanıcının genel rolünden bağımsızdır. Servis katmanı
// başka bir değer gelirse reddeder.
public record EditorGrantDto(int UserId, Role Role);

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
    string? DutyDescription = null,
    List<EditorGrantDto>? EditorGrants = null,
    bool IsPrivate = false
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

public record EditorGrantResponse(UserSummary User, Role Role);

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
    List<EditorGrantResponse> EditorGrants,
    bool IsResolved,
    string? ResultNote,
    DateTime? ResolvedAt,
    UserSummary? ResolvedBy,
    DateTime? ReopenedAt,
    UserSummary? ReopenedBy,
    List<ResolutionEntryResponse> Resolutions,
    bool IsPrivate
);

public record SetTaskEditorsRequest(List<EditorGrantDto> EditorGrants);

public record SetMyResolutionRequest(bool IsResolved, string? Report = null);

public record ForceResolveRequest(bool IsResolved, string? Report = null);

public record CreateStatusRequest(string Name);

public record UpdateStatusRequest(string Name);

public record SetStatusColorRequest(string? Color);
