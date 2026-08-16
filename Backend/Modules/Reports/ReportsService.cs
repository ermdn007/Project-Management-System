using System.Text.Json;
using Backend.Common;
using Backend.Data;
using Backend.Modules.ActivityLog;
using Backend.Modules.Auth;
using Backend.Modules.CustomTable;
using Backend.Modules.RoutineWorkLog;
using Backend.Modules.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.Reports;

public class ReportsService(
    AppDbContext db,
    ICurrentUserService currentUser,
    TasksService tasksService,
    CustomTableService tableService,
    RoutineWorkLogService workLogService,
    ActivityLogService activityLog)
{
    public async Task<TaskReportDetailDto?> GenerateAsync(int taskId)
    {
        // TasksService.GetByIdAsync already enforces task visibility (admin, creator,
        // assignee or editor), so a null here means either "doesn't exist" or "can't see it" —
        // both correctly result in a 404 from the controller rather than leaking data.
        var task = await tasksService.GetByIdAsync(taskId);
        if (task is null)
        {
            return null;
        }

        CustomTableResponse? table = null;
        List<WorkLogResponse>? workLogs = null;
        var usedTags = new List<Tags.TagDto>();

        if (task.IsRoutine)
        {
            workLogs = await workLogService.GetForTaskAsync(taskId);
        }
        else
        {
            table = await tableService.GetForTaskAsync(taskId);
            if (table is not null)
            {
                usedTags = table.Rows
                    .SelectMany(r => r.Cells.Values)
                    .SelectMany(c => c.Tags)
                    .GroupBy(t => t.Id)
                    .Select(g => g.First())
                    .OrderBy(t => t.Name)
                    .ToList();
            }
        }

        var snapshot = new TaskReportSnapshot(task, table, workLogs, usedTags);
        var generatedByUser = await db.Users.FindAsync(currentUser.UserId);

        var entity = new TaskReport
        {
            TaskItemId = taskId,
            TaskTitle = task.Title,
            IsRoutine = task.IsRoutine,
            GeneratedByUserId = currentUser.UserId,
            SnapshotJson = JsonSerializer.Serialize(snapshot),
        };
        db.TaskReports.Add(entity);

        activityLog.Log(currentUser.UserId, $"\"{task.Title}\" için rapor oluşturdu.", ActivityCategory.Create, taskId);

        await db.SaveChangesAsync();

        return new TaskReportDetailDto(entity.Id, entity.TaskItemId, entity.TaskTitle, entity.IsRoutine, entity.GeneratedAt, DisplayName(generatedByUser), snapshot);
    }

    public async Task<List<TaskReportSummaryDto>> GetHistoryAsync()
    {
        var query = db.TaskReports
            .Include(r => r.GeneratedBy)
            .Include(r => r.TaskItem).ThenInclude(t => t!.Assignees)
            .Include(r => r.TaskItem).ThenInclude(t => t!.Editors)
            .AsQueryable();

        if (!currentUser.IsAdmin)
        {
            query = query.Where(r =>
                r.GeneratedByUserId == currentUser.UserId ||
                (r.TaskItem != null &&
                    (r.TaskItem.CreatedByUserId == currentUser.UserId ||
                     r.TaskItem.Assignees.Any(a => a.Id == currentUser.UserId) ||
                     r.TaskItem.Editors.Any(e => e.Id == currentUser.UserId))));
        }

        var reports = await query.OrderByDescending(r => r.GeneratedAt).ToListAsync();

        return reports
            .Select(r => new TaskReportSummaryDto(r.Id, r.TaskItemId, r.TaskTitle, r.IsRoutine, r.GeneratedAt, DisplayName(r.GeneratedBy)))
            .ToList();
    }

    public async Task<TaskReportDetailDto?> GetByIdAsync(int id)
    {
        var report = await db.TaskReports
            .Include(r => r.GeneratedBy)
            .Include(r => r.TaskItem).ThenInclude(t => t!.Assignees)
            .Include(r => r.TaskItem).ThenInclude(t => t!.Editors)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (report is null)
        {
            return null;
        }

        if (!currentUser.IsAdmin && report.GeneratedByUserId != currentUser.UserId)
        {
            var task = report.TaskItem;
            var isVisible = task is not null &&
                (task.CreatedByUserId == currentUser.UserId ||
                 task.Assignees.Any(a => a.Id == currentUser.UserId) ||
                 task.Editors.Any(e => e.Id == currentUser.UserId));

            if (!isVisible)
            {
                throw new ForbiddenException();
            }
        }

        var snapshot = JsonSerializer.Deserialize<TaskReportSnapshot>(report.SnapshotJson)!;
        return new TaskReportDetailDto(report.Id, report.TaskItemId, report.TaskTitle, report.IsRoutine, report.GeneratedAt, DisplayName(report.GeneratedBy), snapshot);
    }

    private static string DisplayName(User? user)
    {
        if (user is null)
        {
            return "?";
        }

        var fullName = $"{user.FirstName} {user.LastName}".Trim();
        return string.IsNullOrWhiteSpace(fullName) ? user.Email : fullName;
    }
}
