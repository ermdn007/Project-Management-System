using Backend.Common;
using Backend.Data;
using Backend.Modules.ActivityLog;
using Backend.Modules.Auth;
using Backend.Modules.Notifications;
using Backend.Modules.TaskNotes;
using Backend.Modules.Tasks;
using Backend.Modules.Users;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.RoutineWorkLog;

public class RoutineWorkLogService(AppDbContext db, ICurrentUserService currentUser, NotificationService notificationService, ActivityLogService activityLog)
{
    private async Task EnsureCanEditTaskAsync(int taskId)
    {
        if (currentUser.IsVisitor)
        {
            throw new ForbiddenException();
        }

        if (currentUser.IsAdmin)
        {
            return;
        }

        var task = await db.Tasks
            .Include(t => t.Editors)
            .Where(t => t.Id == taskId && t.DeletedAt == null)
            .FirstOrDefaultAsync();

        var isCreator = task?.CreatedByUserId == currentUser.UserId;
        var isEditor = task?.Editors.Any(e => e.Id == currentUser.UserId) ?? false;

        if (!isCreator && !isEditor)
        {
            throw new ForbiddenException();
        }
    }

    private static IEnumerable<int> RequiredApproverIds(RoutineWorkLog log) =>
        log.Assignees.Count > 0
            ? log.Assignees.Select(a => a.Id)
            : log.CreatedByUserId is int creatorId ? [creatorId] : [];

    public async Task<List<WorkLogResponse>?> GetForTaskAsync(int taskId)
    {
        var task = await db.Tasks
            .Include(t => t.Assignees)
            .Include(t => t.Editors)
            .FirstOrDefaultAsync(t => t.Id == taskId && t.DeletedAt == null);
        if (task is null)
        {
            return null;
        }

        if (!currentUser.IsAdmin && !TaskVisibility.IsVisibleTo(task, currentUser.UserId))
        {
            throw new ForbiddenException();
        }

        var logs = await db.RoutineWorkLogs
            .Include(w => w.CreatedBy)
            .Include(w => w.ResolvedBy)
            .Include(w => w.ReopenedBy)
            .Include(w => w.Assignees)
            .Include(w => w.Resolutions).ThenInclude(r => r.User)
            .Include(w => w.Notes).ThenInclude(n => n.CreatedBy)
            .Include(w => w.Notes).ThenInclude(n => n.Attachments).ThenInclude(a => a.UploadedBy)
            .Where(w => w.TaskItemId == taskId && w.DeletedAt == null)
            .OrderByDescending(w => w.CreatedAt)
            .ToListAsync();

        return logs.Select(ToResponse).ToList();
    }

    public async Task<WorkLogResponse?> CreateAsync(int taskId, CreateWorkLogRequest request)
    {
        var task = await db.Tasks.Include(t => t.Assignees).FirstOrDefaultAsync(t => t.Id == taskId && t.DeletedAt == null);
        if (task is null)
        {
            return null;
        }

        await EnsureCanEditTaskAsync(taskId);

        ReopenTaskIfResolved(task);

        var log = new RoutineWorkLog
        {
            TaskItemId = taskId,
            Note = request.Note,
            Description = request.Description,
            CreatedByUserId = currentUser.UserId,
        };
        db.RoutineWorkLogs.Add(log);

        var creator = await db.Users.FindAsync(currentUser.UserId);
        if (creator is not null)
        {
            log.Assignees.Add(creator);
        }

        var recipientIds = task.Assignees.Select(a => a.Id).Where(id => id != currentUser.UserId);
        notificationService.NotifyMany(recipientIds, $"\"{task.Title}\" günlük görevine yeni bir görevlendirme eklendi: \"{request.Note}\"", NotificationCategory.Create, taskId);
        activityLog.Log(currentUser.UserId, $"\"{task.Title}\" günlük görevine yeni bir kayıt ekledi: \"{request.Note}\".", ActivityCategory.Create, taskId);

        if (request.AssigneeUserIds is { Count: > 0 })
        {
            var existingAssigneeIds = task.Assignees.Select(a => a.Id).ToHashSet();
            var newAssigneeIds = request.AssigneeUserIds.Where(id => !existingAssigneeIds.Contains(id)).ToList();

            if (newAssigneeIds.Count > 0)
            {
                var newAssignees = await db.Users.Where(u => newAssigneeIds.Contains(u.Id)).ToListAsync();
                foreach (var assignee in newAssignees)
                {
                    task.Assignees.Add(assignee);
                }

                var newAssigneeRecipientIds = newAssignees.Select(a => a.Id).Where(id => id != currentUser.UserId);
                notificationService.NotifyMany(newAssigneeRecipientIds, $"\"{task.Title}\" günlük görevine atandınız.", NotificationCategory.Assignment, taskId);
            }

            var logAssignees = await db.Users.Where(u => request.AssigneeUserIds.Contains(u.Id)).ToListAsync();
            foreach (var assignee in logAssignees)
            {
                if (!log.Assignees.Any(a => a.Id == assignee.Id))
                {
                    log.Assignees.Add(assignee);
                }
            }
        }

        await db.SaveChangesAsync();

        log.CreatedBy = creator;
        return ToResponse(log);
    }

    public async Task<WorkLogResponse?> UpdateAsync(int id, UpdateWorkLogRequest request)
    {
        var log = await db.RoutineWorkLogs
            .Include(w => w.CreatedBy)
            .Include(w => w.ResolvedBy)
            .Include(w => w.ReopenedBy)
            .Include(w => w.Assignees)
            .Include(w => w.Resolutions).ThenInclude(r => r.User)
            .Include(w => w.Notes).ThenInclude(n => n.CreatedBy)
            .Include(w => w.Notes).ThenInclude(n => n.Attachments).ThenInclude(a => a.UploadedBy)
            .FirstOrDefaultAsync(w => w.Id == id && w.DeletedAt == null);

        if (log is null)
        {
            return null;
        }

        if (log.IsResolved)
        {
            throw new ForbiddenException();
        }

        await EnsureCanEditTaskAsync(log.TaskItemId);

        var oldNote = log.Note;
        log.Note = request.Note;
        log.Description = request.Description;

        var taskTitle = await db.Tasks.Where(t => t.Id == log.TaskItemId).Select(t => t.Title).FirstOrDefaultAsync() ?? "?";
        activityLog.Log(currentUser.UserId, $"\"{taskTitle}\" günlük görevindeki \"{oldNote}\" kaydını \"{request.Note}\" olarak güncelledi.", ActivityCategory.Edit, log.TaskItemId);

        if (request.AssigneeUserIds is { Count: > 0 })
        {
            var task = await db.Tasks.Include(t => t.Assignees).FirstOrDefaultAsync(t => t.Id == log.TaskItemId && t.DeletedAt == null);
            if (task is not null)
            {
                var existingAssigneeIds = task.Assignees.Select(a => a.Id).ToHashSet();
                var newAssigneeIds = request.AssigneeUserIds.Where(id => !existingAssigneeIds.Contains(id)).ToList();

                if (newAssigneeIds.Count > 0)
                {
                    var newAssignees = await db.Users.Where(u => newAssigneeIds.Contains(u.Id)).ToListAsync();
                    foreach (var assignee in newAssignees)
                    {
                        task.Assignees.Add(assignee);
                    }

                    var newAssigneeRecipientIds = newAssignees.Select(a => a.Id).Where(id => id != currentUser.UserId);
                    notificationService.NotifyMany(newAssigneeRecipientIds, $"\"{task.Title}\" günlük görevine atandınız.", NotificationCategory.Assignment, log.TaskItemId);
                }
            }

            var logAssignees = await db.Users.Where(u => request.AssigneeUserIds.Contains(u.Id)).ToListAsync();
            foreach (var assignee in logAssignees)
            {
                if (!log.Assignees.Any(a => a.Id == assignee.Id))
                {
                    log.Assignees.Add(assignee);
                }
            }
        }

        await db.SaveChangesAsync();
        return ToResponse(log);
    }

    public async Task<WorkLogResponse?> SetMyResolutionAsync(int id, SetMyLogResolutionRequest request)
    {
        var log = await db.RoutineWorkLogs
            .Include(w => w.CreatedBy)
            .Include(w => w.ResolvedBy)
            .Include(w => w.ReopenedBy)
            .Include(w => w.Assignees)
            .Include(w => w.Resolutions).ThenInclude(r => r.User)
            .Include(w => w.Notes).ThenInclude(n => n.CreatedBy)
            .Include(w => w.Notes).ThenInclude(n => n.Attachments).ThenInclude(a => a.UploadedBy)
            .FirstOrDefaultAsync(w => w.Id == id && w.DeletedAt == null);

        if (log is null)
        {
            return null;
        }

        if (!RequiredApproverIds(log).Contains(currentUser.UserId))
        {
            throw new ForbiddenException();
        }

        if (request.IsResolved && !currentUser.IsAdmin && string.IsNullOrWhiteSpace(request.Report))
        {
            throw new ValidationException("report.required", "A report is required.");
        }

        var wasResolved = log.IsResolved;

        var myResolution = log.Resolutions.FirstOrDefault(r => r.UserId == currentUser.UserId);
        if (myResolution is null)
        {
            myResolution = new RoutineWorkLogResolution { RoutineWorkLogId = log.Id, UserId = currentUser.UserId };
            db.RoutineWorkLogResolutions.Add(myResolution);
            log.Resolutions.Add(myResolution);
        }

        myResolution.IsResolved = request.IsResolved;
        myResolution.Report = request.IsResolved ? request.Report?.Trim() : null;
        myResolution.ResolvedAt = request.IsResolved ? DateTime.UtcNow : null;

        var requiredIds = RequiredApproverIds(log).ToList();
        var allResolved = requiredIds.Count > 0 &&
            requiredIds.All(uid => log.Resolutions.Any(r => r.UserId == uid && r.IsResolved));

        var task = await db.Tasks.FindAsync(log.TaskItemId);

        if (task is not null)
        {
            var action = request.IsResolved ? "sonuçlandırdı" : "yeniden açtı";
            activityLog.Log(currentUser.UserId, $"\"{task.Title}\" günlük görevindeki \"{log.Note}\" kaydındaki kendi sorumluluğunu {action}.", ActivityCategory.Resolve, log.TaskItemId);
        }

        if (allResolved && !wasResolved)
        {
            log.IsResolved = true;
            log.ResolvedAt = DateTime.UtcNow;
            log.ResolvedByUserId = null;
            log.ResultNote = null;
            log.ReopenedAt = null;
            log.ReopenedByUserId = null;
            log.ReopenedBy = null;

            if (task is not null)
            {
                await notificationService.NotifyAdminsAsync(
                    $"\"{task.Title}\" günlük görevinde \"{log.Note}\" kaydı tüm sorumlular tarafından sonuçlandırıldı.",
                    NotificationCategory.Resolve,
                    log.TaskItemId,
                    currentUser.UserId
                );
            }
        }
        else if (!allResolved && wasResolved)
        {
            log.IsResolved = false;
            log.ResolvedAt = null;
            log.ResolvedByUserId = null;
            log.ResultNote = null;
            ReopenTaskIfResolved(task);
        }

        await db.SaveChangesAsync();
        return ToResponse(log);
    }

    public async Task<WorkLogResponse?> ForceResolveAsync(int id, ForceResolveLogRequest request)
    {
        if (!currentUser.IsAdmin)
        {
            throw new ForbiddenException();
        }

        var log = await db.RoutineWorkLogs
            .Include(w => w.CreatedBy)
            .Include(w => w.ResolvedBy)
            .Include(w => w.ReopenedBy)
            .Include(w => w.Assignees)
            .Include(w => w.Resolutions).ThenInclude(r => r.User)
            .Include(w => w.Notes).ThenInclude(n => n.CreatedBy)
            .Include(w => w.Notes).ThenInclude(n => n.Attachments).ThenInclude(a => a.UploadedBy)
            .FirstOrDefaultAsync(w => w.Id == id && w.DeletedAt == null);

        if (log is null)
        {
            return null;
        }

        var wasResolved = log.IsResolved;

        log.IsResolved = request.IsResolved;
        log.ResultNote = request.IsResolved ? request.Report : null;
        log.ResolvedAt = request.IsResolved ? (log.ResolvedAt ?? DateTime.UtcNow) : null;
        log.ResolvedByUserId = request.IsResolved ? currentUser.UserId : null;
        log.ResolvedBy = request.IsResolved ? await db.Users.FindAsync(currentUser.UserId) : null;

        if (request.IsResolved)
        {
            log.ReopenedAt = null;
            log.ReopenedByUserId = null;
            log.ReopenedBy = null;
        }
        else
        {
            log.ReopenedAt = DateTime.UtcNow;
            log.ReopenedByUserId = currentUser.UserId;
            log.ReopenedBy = await db.Users.FindAsync(currentUser.UserId);
        }

        var task = await db.Tasks.FindAsync(log.TaskItemId);
        var recipientIds = RequiredApproverIds(log).Where(uid => uid != currentUser.UserId);

        if (!wasResolved && request.IsResolved)
        {
            if (task is not null)
            {
                await notificationService.NotifyAdminsAsync(
                    $"\"{task.Title}\" günlük görevinde \"{log.Note}\" kaydı zorla sonuçlandırıldı.",
                    NotificationCategory.Resolve,
                    log.TaskItemId,
                    currentUser.UserId
                );
                notificationService.NotifyMany(
                    recipientIds,
                    $"\"{task.Title}\" günlük görevinde \"{log.Note}\" kaydı zorla sonuçlandırıldı.",
                    NotificationCategory.Resolve,
                    log.TaskItemId
                );
                activityLog.Log(currentUser.UserId, $"\"{task.Title}\" günlük görevindeki \"{log.Note}\" kaydını zorla sonuçlandırdı.", ActivityCategory.Resolve, log.TaskItemId);
            }
        }
        else if (!request.IsResolved)
        {
            if (task is not null)
            {
                notificationService.NotifyMany(
                    recipientIds,
                    $"\"{task.Title}\" günlük görevinde \"{log.Note}\" kaydı zorla yeniden açıldı.",
                    NotificationCategory.Resolve,
                    log.TaskItemId
                );
                activityLog.Log(currentUser.UserId, $"\"{task.Title}\" günlük görevindeki \"{log.Note}\" kaydını zorla yeniden açtı.", ActivityCategory.Resolve, log.TaskItemId);
            }
            ReopenTaskIfResolved(task);
        }

        await db.SaveChangesAsync();
        return ToResponse(log);
    }

    /// Adding a new record or reopening one means the routine task isn't actually
    /// finished anymore, even though it was marked "Sonuçlandı" — so pull it back
    /// into "Devam Ediyor" automatically instead of leaving a stale resolved state.
    private static void ReopenTaskIfResolved(TaskItem? task)
    {
        if (task is null || !task.IsResolved)
        {
            return;
        }

        task.IsResolved = false;
        task.ResolvedAt = null;
        task.ResolvedByUserId = null;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var log = await db.RoutineWorkLogs.FirstOrDefaultAsync(l => l.Id == id && l.DeletedAt == null);
        if (log is null)
        {
            return false;
        }

        await EnsureCanEditTaskAsync(log.TaskItemId);

        log.DeletedAt = DateTime.UtcNow;
        log.DeletedByUserId = currentUser.UserId;

        var taskTitle = await db.Tasks.Where(t => t.Id == log.TaskItemId).Select(t => t.Title).FirstOrDefaultAsync() ?? "?";
        activityLog.Log(currentUser.UserId, $"\"{taskTitle}\" günlük görevindeki \"{log.Note}\" kaydını sildi.", ActivityCategory.Delete, log.TaskItemId);

        await db.SaveChangesAsync();
        return true;
    }

    private static string? DisplayName(User? user)
    {
        if (user is null)
        {
            return null;
        }

        var fullName = $"{user.FirstName} {user.LastName}".Trim();
        return string.IsNullOrWhiteSpace(fullName) ? user.Email : fullName;
    }

    private static WorkLogResponse ToResponse(RoutineWorkLog log)
    {
        var effectiveAssignees = log.Assignees.Count > 0
            ? log.Assignees.ToList()
            : log.CreatedBy is not null ? new List<User> { log.CreatedBy } : new List<User>();

        return new WorkLogResponse(
            log.Id,
            log.Note,
            log.Description,
            log.IsResolved,
            log.ResultNote,
            log.CreatedAt,
            log.ResolvedAt,
            log.CreatedByUserId,
            DisplayName(log.CreatedBy),
            log.ResolvedByUserId,
            DisplayName(log.ResolvedBy),
            log.ReopenedAt,
            log.ReopenedByUserId,
            DisplayName(log.ReopenedBy),
            effectiveAssignees.Select(a => new UserSummary(a.Id, a.Email, a.FirstName, a.LastName, a.Role)).ToList(),
            effectiveAssignees.Select(a =>
            {
                var resolution = log.Resolutions.FirstOrDefault(r => r.UserId == a.Id);
                return new ResolutionEntryResponse(a.Id, DisplayName(a) ?? a.Email, resolution?.IsResolved ?? false, resolution?.Report, resolution?.ResolvedAt);
            }).ToList(),
            log.Notes
                .OrderByDescending(n => n.CreatedAt)
                .Select(n => new TaskNoteResponse(
                    n.Id,
                    n.Content,
                    n.CreatedAt,
                    n.UpdatedAt,
                    n.CreatedByUserId,
                    DisplayName(n.CreatedBy) ?? "",
                    n.Attachments.Select(a => new AttachmentResponse(a.Id, a.FileName, a.ContentType, a.SizeBytes, a.CreatedAt, DisplayName(a.UploadedBy) ?? "")).ToList()
                ))
                .ToList()
        );
    }
}
