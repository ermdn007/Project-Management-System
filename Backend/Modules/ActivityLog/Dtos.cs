namespace Backend.Modules.ActivityLog;

public record ActivityLogEntryResponse(
    int Id,
    string Message,
    ActivityCategory Category,
    int? TaskItemId,
    string? TaskTitle,
    int UserId,
    string UserDisplayName,
    DateTime CreatedAt
);

public record ActivityLogPageResponse(
    List<ActivityLogEntryResponse> Items,
    int TotalCount
);
