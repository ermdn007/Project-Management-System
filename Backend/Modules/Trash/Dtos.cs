namespace Backend.Modules.Trash;

public enum TrashItemType
{
    Task,
    RoutineWorkLog,
    CustomSubTable,
    CustomTable,
    TaskGeneralNote,
    TaskNote,
}

public record TrashItemResponse(
    TrashItemType Type,
    int Id,
    string Title,
    string? SubtitleContext,
    DateTime DeletedAt,
    DateTime ExpiresAt,
    string? DeletedByName
);
