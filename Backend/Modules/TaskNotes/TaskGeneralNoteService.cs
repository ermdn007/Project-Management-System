using Backend.Common;
using Backend.Data;
using Backend.Modules.Auth;
using Backend.Modules.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.TaskNotes;

public class TaskGeneralNoteService(AppDbContext db, ICurrentUserService currentUser, FileStorageService fileStorage)
{
    private async Task EnsureCanAccessTaskAsync(int taskId)
    {
        if (currentUser.IsAdmin)
        {
            return;
        }

        var task = await db.Tasks
            .Include(t => t.Assignees)
            .Include(t => t.Editors)
            .Where(t => t.Id == taskId && t.DeletedAt == null)
            .FirstOrDefaultAsync();

        if (task is null || !TaskVisibility.IsVisibleTo(task, currentUser.UserId))
        {
            throw new ForbiddenException();
        }
    }

    public async Task<List<TaskNoteResponse>?> GetForTaskAsync(int taskId)
    {
        var taskExists = await db.Tasks.AnyAsync(t => t.Id == taskId && t.DeletedAt == null);
        if (!taskExists)
        {
            return null;
        }

        await EnsureCanAccessTaskAsync(taskId);

        var notes = await db.TaskGeneralNotes
            .Include(n => n.CreatedBy)
            .Include(n => n.Attachments).ThenInclude(a => a.UploadedBy)
            .Where(n => n.TaskItemId == taskId && n.DeletedAt == null)
            .OrderByDescending(n => n.CreatedAt)
            .ToListAsync();

        return notes.Select(ToResponse).ToList();
    }

    public async Task<TaskNoteResponse?> CreateAsync(int taskId, CreateTaskNoteRequest request)
    {
        var taskExists = await db.Tasks.AnyAsync(t => t.Id == taskId && t.DeletedAt == null);
        if (!taskExists)
        {
            return null;
        }

        // B-10: Ziyaretçi yalnızca görüntüler; CustomTable ve RoutineWorkLog servisleriyle aynı kural.
        if (currentUser.IsVisitor)
        {
            throw new ForbiddenException();
        }

        await EnsureCanAccessTaskAsync(taskId);

        if (string.IsNullOrWhiteSpace(request.Content))
        {
            throw new ValidationException("note.empty", "Note content cannot be empty.");
        }

        var note = new TaskGeneralNote
        {
            TaskItemId = taskId,
            Content = request.Content.Trim(),
            CreatedByUserId = currentUser.UserId,
        };
        db.TaskGeneralNotes.Add(note);
        await db.SaveChangesAsync();

        note.CreatedBy = await db.Users.FindAsync(currentUser.UserId);
        return ToResponse(note);
    }

    public async Task<TaskNoteResponse?> UpdateAsync(int id, UpdateTaskNoteRequest request)
    {
        var note = await db.TaskGeneralNotes
            .Include(n => n.CreatedBy)
            .Include(n => n.TaskItem)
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

        // Sonuçlanan bir görevin notları artık geçmiş kayıttır; admin dışında kimse
        // düzenleyemez.
        if (note.TaskItem?.IsResolved == true && !currentUser.IsAdmin)
        {
            throw new ForbiddenException();
        }

        if (string.IsNullOrWhiteSpace(request.Content))
        {
            throw new ValidationException("note.empty", "Note content cannot be empty.");
        }

        note.Content = request.Content.Trim();
        note.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return ToResponse(note);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var note = await db.TaskGeneralNotes.FirstOrDefaultAsync(n => n.Id == id && n.DeletedAt == null);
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
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<List<AttachmentResponse>?> UploadAttachmentsAsync(int noteId, IFormFileCollection files)
    {
        var note = await db.TaskGeneralNotes.FirstOrDefaultAsync(n => n.Id == noteId && n.DeletedAt == null);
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
        var created = new List<TaskGeneralNoteAttachment>();

        foreach (var file in files)
        {
            var (storedFileName, sizeBytes) = await fileStorage.SaveAsync(file);
            var attachment = new TaskGeneralNoteAttachment
            {
                TaskGeneralNoteId = noteId,
                FileName = file.FileName,
                StoredFileName = storedFileName,
                ContentType = FileTypePolicy.ContentTypeFor(file.FileName)!, // B-07: içerik türünü istemci değil sunucu belirler
                SizeBytes = sizeBytes,
                UploadedByUserId = currentUser.UserId,
                UploadedBy = uploadedBy,
            };
            db.TaskGeneralNoteAttachments.Add(attachment);
            created.Add(attachment);
        }

        await db.SaveChangesAsync();
        return created.Select(ToAttachmentResponse).ToList();
    }

    public async Task<bool> DeleteAttachmentAsync(int attachmentId)
    {
        var attachment = await db.TaskGeneralNoteAttachments
            .Include(a => a.TaskGeneralNote)
            .FirstOrDefaultAsync(a => a.Id == attachmentId);

        if (attachment?.TaskGeneralNote is null || attachment.TaskGeneralNote.DeletedAt != null)
        {
            return false;
        }

        if (!currentUser.IsAdmin && attachment.TaskGeneralNote.CreatedByUserId != currentUser.UserId)
        {
            throw new ForbiddenException();
        }

        fileStorage.Delete(attachment.StoredFileName);
        db.TaskGeneralNoteAttachments.Remove(attachment);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<(string PhysicalPath, string FileName, string ContentType)?> GetAttachmentForDownloadAsync(int attachmentId)
    {
        var attachment = await db.TaskGeneralNoteAttachments
            .Include(a => a.TaskGeneralNote)
            .FirstOrDefaultAsync(a => a.Id == attachmentId);

        if (attachment?.TaskGeneralNote is null || attachment.TaskGeneralNote.DeletedAt != null)
        {
            return null;
        }

        var taskExists = await db.Tasks.AnyAsync(t => t.Id == attachment.TaskGeneralNote.TaskItemId && t.DeletedAt == null);
        if (!taskExists)
        {
            return null;
        }

        await EnsureCanAccessTaskAsync(attachment.TaskGeneralNote.TaskItemId);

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

    private static AttachmentResponse ToAttachmentResponse(TaskGeneralNoteAttachment attachment) => new(
        attachment.Id,
        attachment.FileName,
        attachment.ContentType,
        attachment.SizeBytes,
        attachment.CreatedAt,
        DisplayName(attachment.UploadedBy)
    );

    private static TaskNoteResponse ToResponse(TaskGeneralNote note) => new(
        note.Id,
        note.Content,
        note.CreatedAt,
        note.UpdatedAt,
        note.CreatedByUserId,
        DisplayName(note.CreatedBy),
        note.Attachments.Select(ToAttachmentResponse).ToList()
    );
}
