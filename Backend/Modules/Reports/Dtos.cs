using Backend.Modules.CustomTable;
using Backend.Modules.RoutineWorkLog;
using Backend.Modules.Tags;
using Backend.Modules.Tasks;

namespace Backend.Modules.Reports;

public record TaskReportSnapshot(
    TaskResponse Task,
    CustomTableResponse? Table,
    List<WorkLogResponse>? WorkLogs,
    List<TagDto> UsedTags
);

public record TaskReportSummaryDto(int Id, int? TaskId, string TaskTitle, bool IsRoutine, DateTime GeneratedAt, string GeneratedByName);

public record TaskReportDetailDto(
    int Id,
    int? TaskId,
    string TaskTitle,
    bool IsRoutine,
    DateTime GeneratedAt,
    string GeneratedByName,
    TaskReportSnapshot Content
);
