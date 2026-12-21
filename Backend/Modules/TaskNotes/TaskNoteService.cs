using Backend.Common;
using Backend.Data;
using Backend.Modules.ActivityLog;
using Backend.Modules.Auth;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.TaskNotes;

public class TaskNoteService(AppDbContext db, ICurrentUserService currentUser, FileStorageService fileStorage, ActivityLogService activityLog)
{
    private async Task<string> GetTaskTitleAsync(int taskId) =>
        await db.Tasks.Where(t => t.Id == taskId).Select(t => t.Title).FirstOrDefaultAsync() ?? "?";

    private async Task<int?> EnsureCanAccessLogAsync(int workLogId)
    {
        var log = await db.RoutineWorkLogs
            .Include(w => w.TaskItem)
            .ThenInclude(t => t!.Assignees)
            .Include(w => w.TaskItem)
            .ThenInclude(t => t!.Editors)
            .FirstOrDefaultAsync(w => w.Id == workLogId && w.DeletedAt == null);

        if (log?.TaskItem is null || log.TaskItem.DeletedAt != null)
        {
            return null;
        }

        if (currentUser.IsAdmin)
        {
            return log.TaskItemId;
        }

        var task = log.TaskItem;
        var isCreator = task.CreatedByUserId == currentUser.UserId;
        var isAssignee = task.Assignees.Any(a => a.Id == currentUser.UserId);
        var isEditor = task.Editors.Any(e => e.Id == currentUser.UserId);

        if (!isCreator && !isAssignee && !isEditor)
        {
            throw new ForbiddenException();
        }

        return log.TaskItemId;
    }

    public async Task<List<TaskNoteResponse>?> GetForLogAsync(int workLogId)
    {
        var taskId = await EnsureCanAccessLogAsync(workLogId);
        if (taskId is null)
        {
            return null;
        }

        var notes = await db.TaskNotes
            .Include(n => n.CreatedBy)
            .Include(n => n.Attachments).ThenInclude(a => a.UploadedBy)
            .Where(n => n.RoutineWorkLogId == workLogId && n.DeletedAt == null)
            .OrderByDescending(n => n.CreatedAt)
            .ToListAsync();

        return notes.Select(ToResponse).ToList();
    }

    public async Task<TaskNoteResponse?> CreateAsync(int workLogId, CreateTaskNoteRequest request)
    {
        var taskId = await EnsureCanAccessLogAsync(workLogId);
        if (taskId is null)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(request.Content))
        {
            throw new ValidationException("note.empty", "Note content cannot be empty.");
        }

        var note = new TaskNote
        {
            RoutineWorkLogId = workLogId,
            Content = request.Content.Trim(),
            CreatedByUserId = currentUser.UserId,
        };
        db.TaskNotes.Add(note);

        var taskTitle = await GetTaskTitleAsync(taskId.Value);
        activityLog.Log(currentUser.UserId, $"\"{taskTitle}\" günlük görevine not ekledi: \"{note.Content}\".", ActivityCategory.Create, taskId.Value);

        await db.SaveChangesAsync();

        note.CreatedBy = await db.Users.FindAsync(currentUser.UserId);
        return ToResponse(note);
    }

    public async Task<TaskNoteResponse?> UpdateAsync(int id, UpdateTaskNoteRequest request)
    {
        var note = await db.TaskNotes
            .Include(n => n.CreatedBy)
            .Include(n => n.RoutineWorkLog)
            .Include(n => n.Attachments).ThenInclude(a => a.UploadedBy)
            .FirstOrDefaultAsync(n => n.Id == id && n.DeletedAt == null);

        if (note is null)
        {
            return null;
        }

        if (note.CreatedByUserId != currentUser.UserId && !currentUser.IsAdmin)
        {
            throw new ForbiddenException();
        }

        // Sonuçlanan bir iş akışı kaydının notları artık geçmiş kayıttır; admin dışında
        // kimse düzenleyemez.
        if (note.RoutineWorkLog?.IsResolved == true && !currentUser.IsAdmin)
        {
            throw new ForbiddenException();
        }

        if (string.IsNullOrWhiteSpace(request.Content))
        {
            throw new ValidationException("note.empty", "Note content cannot be empty.");
        }

        note.Content = request.Content.Trim();
        note.UpdatedAt = DateTime.UtcNow;

        if (note.RoutineWorkLog is not null)
        {
            var taskTitle = await GetTaskTitleAsync(note.RoutineWorkLog.TaskItemId);
            activityLog.Log(currentUser.UserId, $"\"{taskTitle}\" günlük görevindeki notunu güncelledi.", ActivityCategory.Edit, note.RoutineWorkLog.TaskItemId);
        }

        await db.SaveChangesAsync();
        return ToResponse(note);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var note = await db.TaskNotes.Include(n => n.RoutineWorkLog).FirstOrDefaultAsync(n => n.Id == id && n.DeletedAt == null);
        if (note is null)
        {
            return false;
        }

        if (!currentUser.IsAdmin && note.CreatedByUserId != currentUser.UserId)
        {
            throw new ForbiddenException();
        }

        note.DeletedAt = DateTime.UtcNow;
        note.DeletedByUserId = currentUser.UserId;

        if (note.RoutineWorkLog is not null)
        {
            var taskTitle = await GetTaskTitleAsync(note.RoutineWorkLog.TaskItemId);
            activityLog.Log(currentUser.UserId, $"\"{taskTitle}\" günlük görevindeki notunu sildi.", ActivityCategory.Delete, note.RoutineWorkLog.TaskItemId);
        }

        await db.SaveChangesAsync();
        return true;
    }

    public async Task<List<AttachmentResponse>?> UploadAttachmentsAsync(int noteId, IFormFileCollection files)
    {
        var note = await db.TaskNotes.FirstOrDefaultAsync(n => n.Id == noteId && n.DeletedAt == null);
        if (note is null)
        {
            return null;
        }

        if (note.CreatedByUserId != currentUser.UserId)
        {
            throw new ForbiddenException();
        }

        if (files.Count == 0)
        {
            throw new ValidationException("file.notSelected", "No file selected.");
        }

        var uploadedBy = await db.Users.FindAsync(currentUser.UserId);
        var created = new List<TaskNoteAttachment>();

        foreach (var file in files)
        {
            var (storedFileName, sizeBytes) = await fileStorage.SaveAsync(file);
            var attachment = new TaskNoteAttachment
            {
                TaskNoteId = noteId,
                FileName = file.FileName,
                StoredFileName = storedFileName,
                ContentType = FileTypePolicy.ContentTypeFor(file.FileName)!, // B-07: içerik türünü istemci değil sunucu belirler
                SizeBytes = sizeBytes,
                UploadedByUserId = currentUser.UserId,
                UploadedBy = uploadedBy,
            };
            db.TaskNoteAttachments.Add(attachment);
            created.Add(attachment);
        }

        await db.SaveChangesAsync();
        return created.Select(ToAttachmentResponse).ToList();
    }

    public async Task<bool> DeleteAttachmentAsync(int attachmentId)
    {
        var attachment = await db.TaskNoteAttachments
            .Include(a => a.TaskNote)
            .FirstOrDefaultAsync(a => a.Id == attachmentId);

        if (attachment?.TaskNote is null || attachment.TaskNote.DeletedAt != null)
        {
            return false;
        }

        if (!currentUser.IsAdmin && attachment.TaskNote.CreatedByUserId != currentUser.UserId)
        {
            throw new ForbiddenException();
        }

        fileStorage.Delete(attachment.StoredFileName);
        db.TaskNoteAttachments.Remove(attachment);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<(string PhysicalPath, string FileName, string ContentType)?> GetAttachmentForDownloadAsync(int attachmentId)
    {
        var attachment = await db.TaskNoteAttachments
            .Include(a => a.TaskNote)
            .ThenInclude(n => n!.RoutineWorkLog)
            .FirstOrDefaultAsync(a => a.Id == attachmentId);

        if (attachment?.TaskNote?.RoutineWorkLogId is not int workLogId || attachment.TaskNote.DeletedAt != null)
        {
            return null;
        }

        if (await EnsureCanAccessLogAsync(workLogId) is null)
        {
            return null;
        }

        return (fileStorage.GetPhysicalPath(attachment.StoredFileName), attachment.FileName, attachment.ContentType);
    }

    private static string DisplayName(User? user)
    {
        if (user is null)
        {
            return "";
        }

        var fullName = $"{user.FirstName} {user.LastName}".Trim();
        return string.IsNullOrWhiteSpace(fullName) ? user.Email : fullName;
    }

    private static AttachmentResponse ToAttachmentResponse(TaskNoteAttachment attachment) => new(
        attachment.Id,
        attachment.FileName,
        attachment.ContentType,
        attachment.SizeBytes,
        attachment.CreatedAt,
        DisplayName(attachment.UploadedBy)
    );

    private static TaskNoteResponse ToResponse(TaskNote note) => new(
        note.Id,
        note.Content,
        note.CreatedAt,
        note.UpdatedAt,
        note.CreatedByUserId,
        DisplayName(note.CreatedBy),
        note.Attachments.Select(ToAttachmentResponse).ToList()
    );
}
