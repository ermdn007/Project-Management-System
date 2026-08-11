namespace Backend.Modules.Notifications;

public record NotificationResponse(
    int Id,
    string Message,
    NotificationCategory Category,
    int? RelatedTaskId,
    bool IsRead,
    DateTime CreatedAt
);
