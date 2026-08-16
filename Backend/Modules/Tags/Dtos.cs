namespace Backend.Modules.Tags;

public record TagDto(int Id, string Name, string? Color);

public record TagReportTaskBreakdown(int TaskId, string TaskTitle, int Count);

public record TagReportItem(int TagId, string TagName, string? Color, int TotalCount, List<TagReportTaskBreakdown> ByTask);
