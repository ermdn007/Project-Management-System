using Backend.Common;
using Backend.Data;
using Backend.Modules.Auth;
using Backend.Modules.CustomTable;
using Backend.Modules.TaskNotes;
using Backend.Modules.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.Trash;

public class TrashService(AppDbContext db, ICurrentUserService currentUser, FileStorageService fileStorage)
{
    private const int RetentionDays = 30;

    public async Task<List<TrashItemResponse>> GetAllAsync()
    {
        var items = new List<TrashItemResponse>();
        items.AddRange(await GetTrashedTasksAsync());
        items.AddRange(await GetTrashedWorkLogsAsync());
        items.AddRange(await GetTrashedSubTablesAsync());
        items.AddRange(await GetTrashedTablesAsync());
        items.AddRange(await GetTrashedGeneralNotesAsync());
        items.AddRange(await GetTrashedLogNotesAsync());
        return items.OrderByDescending(i => i.DeletedAt).ToList();
    }

    private async Task<List<TrashItemResponse>> GetTrashedTasksAsync()
    {
        var query = db.Tasks
            .Include(t => t.DeletedBy)
            .Where(t => t.DeletedAt != null)
            .Where(t => t.ParentTaskId == null || !db.Tasks.Any(p => p.Id == t.ParentTaskId && p.DeletedAt != null));

        if (!currentUser.IsAdmin)
        {
            query = query.Where(t => t.CreatedByUserId == currentUser.UserId);
        }

        var tasks = await query.ToListAsync();

        return tasks.Select(t => new TrashItemResponse(
            TrashItemType.Task,
            t.Id,
            t.Title,
            t.IsRoutine ? "Günlük görev" : t.ParentTaskId != null ? "Alt proje" : "Proje",
            t.DeletedAt!.Value,
            t.DeletedAt.Value.AddDays(RetentionDays),
            DisplayName(t.DeletedBy)
        )).ToList();
    }

    private async Task<List<TrashItemResponse>> GetTrashedWorkLogsAsync()
    {
        var query = db.RoutineWorkLogs
            .Include(w => w.DeletedBy)
            .Include(w => w.TaskItem)
            .Where(w => w.DeletedAt != null && w.TaskItem != null);

        if (!currentUser.IsAdmin)
        {
            query = query.Where(w =>
                w.TaskItem!.CreatedByUserId == currentUser.UserId ||
                w.TaskItem!.Editors.Any(e => e.Id == currentUser.UserId));
        }

        var logs = await query.ToListAsync();

        return logs.Select(w => new TrashItemResponse(
            TrashItemType.RoutineWorkLog,
            w.Id,
            w.Note,
            $"İş akışı kaydı · \"{w.TaskItem!.Title}\"",
            w.DeletedAt!.Value,
            w.DeletedAt.Value.AddDays(RetentionDays),
            DisplayName(w.DeletedBy)
        )).ToList();
    }

    private async Task<List<TrashItemResponse>> GetTrashedSubTablesAsync()
    {
        var deletedGroups = await db.CustomRows
            .Where(r => r.ParentRowId != null && r.DeletedAt != null)
            .GroupBy(r => new { ParentRowId = r.ParentRowId!.Value, DeletedAt = r.DeletedAt!.Value })
            .Select(g => new { g.Key.ParentRowId, g.Key.DeletedAt })
            .ToListAsync();

        // Only the most recent deleted generation per anchor row is restorable/purgeable.
        var latestByRow = deletedGroups
            .GroupBy(g => g.ParentRowId)
            .Select(g => g.OrderByDescending(x => x.DeletedAt).First())
            .ToList();

        var results = new List<TrashItemResponse>();
        foreach (var group in latestByRow)
        {
            var anchorRow = await db.CustomRows
                .Include(r => r.TaskItem)
                .FirstOrDefaultAsync(r => r.Id == group.ParentRowId);

            if (anchorRow?.TaskItem is null)
            {
                continue;
            }

            var isAllowed = currentUser.IsAdmin ||
                anchorRow.TaskItem.CreatedByUserId == currentUser.UserId ||
                await db.Tasks.AnyAsync(t => t.Id == anchorRow.TaskItemId && t.Editors.Any(e => e.Id == currentUser.UserId));

            if (!isAllowed)
            {
                continue;
            }

            results.Add(new TrashItemResponse(
                TrashItemType.CustomSubTable,
                anchorRow.Id,
                anchorRow.SubTableName ?? "Alt Tablo",
                $"Görev tablosu · \"{anchorRow.TaskItem.Title}\"",
                group.DeletedAt,
                group.DeletedAt.AddDays(RetentionDays),
                null
            ));
        }

        return results;
    }

    private async Task<List<TrashItemResponse>> GetTrashedTablesAsync()
    {
        var deletedGroups = await db.CustomRows
            .Where(r => r.ParentRowId == null && r.DeletedAt != null)
            .GroupBy(r => new { r.TaskItemId, DeletedAt = r.DeletedAt!.Value })
            .Select(g => new { g.Key.TaskItemId, g.Key.DeletedAt })
            .ToListAsync();

        // Only the most recent deleted generation per task is restorable/purgeable.
        var latestByTask = deletedGroups
            .GroupBy(g => g.TaskItemId)
            .Select(g => g.OrderByDescending(x => x.DeletedAt).First())
            .ToList();

        var results = new List<TrashItemResponse>();
        foreach (var group in latestByTask)
        {
            var task = await db.Tasks
                .Include(t => t.Editors)
                .FirstOrDefaultAsync(t => t.Id == group.TaskItemId);

            if (task is null)
            {
                continue;
            }

            var isAllowed = currentUser.IsAdmin ||
                task.CreatedByUserId == currentUser.UserId ||
                task.Editors.Any(e => e.Id == currentUser.UserId);

            if (!isAllowed)
            {
                continue;
            }

            results.Add(new TrashItemResponse(
                TrashItemType.CustomTable,
                task.Id,
                task.CustomTableName ?? "Özel Tablo",
                $"Görev tablosu · \"{task.Title}\"",
                group.DeletedAt,
                group.DeletedAt.AddDays(RetentionDays),
                null
            ));
        }

        return results;
    }

    private async Task<List<TrashItemResponse>> GetTrashedGeneralNotesAsync()
    {
        var query = db.TaskGeneralNotes
            .Include(n => n.DeletedBy)
            .Include(n => n.TaskItem)
            .ThenInclude(t => t!.Editors)
            .Where(n => n.DeletedAt != null && n.TaskItem != null);

        if (!currentUser.IsAdmin)
        {
            query = query.Where(n =>
                n.TaskItem!.CreatedByUserId == currentUser.UserId ||
                n.TaskItem!.Editors.Any(e => e.Id == currentUser.UserId));
        }

        var notes = await query.ToListAsync();

        return notes.Select(n => new TrashItemResponse(
            TrashItemType.TaskGeneralNote,
            n.Id,
            n.Content,
            $"Görev notu · \"{n.TaskItem!.Title}\"",
            n.DeletedAt!.Value,
            n.DeletedAt.Value.AddDays(RetentionDays),
            DisplayName(n.DeletedBy)
        )).ToList();
    }

    private async Task<List<TrashItemResponse>> GetTrashedLogNotesAsync()
    {
        var query = db.TaskNotes
            .Include(n => n.DeletedBy)
            .Include(n => n.RoutineWorkLog)
            .ThenInclude(w => w!.TaskItem)
            .ThenInclude(t => t!.Editors)
            .Where(n => n.DeletedAt != null && n.RoutineWorkLog != null && n.RoutineWorkLog.TaskItem != null);

        if (!currentUser.IsAdmin)
        {
            query = query.Where(n =>
                n.RoutineWorkLog!.TaskItem!.CreatedByUserId == currentUser.UserId ||
                n.RoutineWorkLog!.TaskItem!.Editors.Any(e => e.Id == currentUser.UserId));
        }

        var notes = await query.ToListAsync();

        return notes.Select(n => new TrashItemResponse(
            TrashItemType.TaskNote,
            n.Id,
            n.Content,
            $"İş akışı notu · \"{n.RoutineWorkLog!.TaskItem!.Title}\"",
            n.DeletedAt!.Value,
            n.DeletedAt.Value.AddDays(RetentionDays),
            DisplayName(n.DeletedBy)
        )).ToList();
    }

    public async Task<bool> RestoreTaskAsync(int id)
    {
        var task = await db.Tasks.FirstOrDefaultAsync(t => t.Id == id && t.DeletedAt != null);
        if (task is null)
        {
            return false;
        }

        if (!currentUser.IsAdmin && task.CreatedByUserId != currentUser.UserId)
        {
            throw new ForbiddenException();
        }

        await RestoreRecursiveAsync(task);
        await db.SaveChangesAsync();
        return true;
    }

    private async Task RestoreRecursiveAsync(TaskItem task)
    {
        task.DeletedAt = null;
        task.DeletedByUserId = null;

        var children = await db.Tasks.Where(t => t.ParentTaskId == task.Id && t.DeletedAt != null).ToListAsync();
        foreach (var child in children)
        {
            await RestoreRecursiveAsync(child);
        }
    }

    public async Task<bool> RestoreWorkLogAsync(int id)
    {
        var log = await db.RoutineWorkLogs
            .Include(w => w.TaskItem)
            .ThenInclude(t => t!.Editors)
            .FirstOrDefaultAsync(w => w.Id == id && w.DeletedAt != null);

        if (log?.TaskItem is null)
        {
            return false;
        }

        var isAllowed = currentUser.IsAdmin ||
            log.TaskItem.CreatedByUserId == currentUser.UserId ||
            log.TaskItem.Editors.Any(e => e.Id == currentUser.UserId);

        if (!isAllowed)
        {
            throw new ForbiddenException();
        }

        log.DeletedAt = null;
        log.DeletedByUserId = null;
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> RestoreSubTableAsync(int rowId)
    {
        var anchorRow = await db.CustomRows.FindAsync(rowId);
        if (anchorRow is null)
        {
            return false;
        }

        return await RestoreTableInternalAsync(anchorRow.TaskItemId, rowId);
    }

    public async Task<bool> RestoreTableAsync(int taskId)
    {
        return await RestoreTableInternalAsync(taskId, null);
    }

    private async Task<bool> RestoreTableInternalAsync(int taskId, int? parentRowId)
    {
        var (columns, rows, allowed) = await LoadLatestTrashedTableAsync(taskId, parentRowId);
        if (columns is null || rows is null)
        {
            return false;
        }

        if (!allowed)
        {
            throw new ForbiddenException();
        }

        foreach (var column in columns)
        {
            column.DeletedAt = null;
        }
        foreach (var row in rows)
        {
            row.DeletedAt = null;
        }

        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> RestoreGeneralNoteAsync(int id)
    {
        var note = await db.TaskGeneralNotes
            .Include(n => n.TaskItem)
            .ThenInclude(t => t!.Editors)
            .FirstOrDefaultAsync(n => n.Id == id && n.DeletedAt != null);

        if (note?.TaskItem is null)
        {
            return false;
        }

        var isAllowed = currentUser.IsAdmin ||
            note.TaskItem.CreatedByUserId == currentUser.UserId ||
            note.TaskItem.Editors.Any(e => e.Id == currentUser.UserId);

        if (!isAllowed)
        {
            throw new ForbiddenException();
        }

        note.DeletedAt = null;
        note.DeletedByUserId = null;
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> RestoreLogNoteAsync(int id)
    {
        var note = await db.TaskNotes
            .Include(n => n.RoutineWorkLog)
            .ThenInclude(w => w!.TaskItem)
            .ThenInclude(t => t!.Editors)
            .FirstOrDefaultAsync(n => n.Id == id && n.DeletedAt != null);

        if (note?.RoutineWorkLog?.TaskItem is null)
        {
            return false;
        }

        var isAllowed = currentUser.IsAdmin ||
            note.RoutineWorkLog.TaskItem.CreatedByUserId == currentUser.UserId ||
            note.RoutineWorkLog.TaskItem.Editors.Any(e => e.Id == currentUser.UserId);

        if (!isAllowed)
        {
            throw new ForbiddenException();
        }

        note.DeletedAt = null;
        note.DeletedByUserId = null;
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> PurgeTaskAsync(int id)
    {
        var task = await db.Tasks.FirstOrDefaultAsync(t => t.Id == id && t.DeletedAt != null);
        if (task is null)
        {
            return false;
        }

        if (!currentUser.IsAdmin && task.CreatedByUserId != currentUser.UserId)
        {
            throw new ForbiddenException();
        }

        db.Tasks.Remove(task);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> PurgeWorkLogAsync(int id)
    {
        var log = await db.RoutineWorkLogs
            .Include(w => w.TaskItem)
            .ThenInclude(t => t!.Editors)
            .FirstOrDefaultAsync(w => w.Id == id && w.DeletedAt != null);

        if (log?.TaskItem is null)
        {
            return false;
        }

        var isAllowed = currentUser.IsAdmin ||
            log.TaskItem.CreatedByUserId == currentUser.UserId ||
            log.TaskItem.Editors.Any(e => e.Id == currentUser.UserId);

        if (!isAllowed)
        {
            throw new ForbiddenException();
        }

        db.RoutineWorkLogs.Remove(log);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> PurgeGeneralNoteAsync(int id)
    {
        var note = await db.TaskGeneralNotes
            .Include(n => n.TaskItem)
            .ThenInclude(t => t!.Editors)
            .Include(n => n.Attachments)
            .FirstOrDefaultAsync(n => n.Id == id && n.DeletedAt != null);

        if (note?.TaskItem is null)
        {
            return false;
        }

        var isAllowed = currentUser.IsAdmin ||
            note.TaskItem.CreatedByUserId == currentUser.UserId ||
            note.TaskItem.Editors.Any(e => e.Id == currentUser.UserId);

        if (!isAllowed)
        {
            throw new ForbiddenException();
        }

        foreach (var attachment in note.Attachments)
        {
            fileStorage.Delete(attachment.StoredFileName);
        }

        db.TaskGeneralNotes.Remove(note);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> PurgeLogNoteAsync(int id)
    {
        var note = await db.TaskNotes
            .Include(n => n.RoutineWorkLog)
            .ThenInclude(w => w!.TaskItem)
            .ThenInclude(t => t!.Editors)
            .Include(n => n.Attachments)
            .FirstOrDefaultAsync(n => n.Id == id && n.DeletedAt != null);

        if (note?.RoutineWorkLog?.TaskItem is null)
        {
            return false;
        }

        var isAllowed = currentUser.IsAdmin ||
            note.RoutineWorkLog.TaskItem.CreatedByUserId == currentUser.UserId ||
            note.RoutineWorkLog.TaskItem.Editors.Any(e => e.Id == currentUser.UserId);

        if (!isAllowed)
        {
            throw new ForbiddenException();
        }

        foreach (var attachment in note.Attachments)
        {
            fileStorage.Delete(attachment.StoredFileName);
        }

        db.TaskNotes.Remove(note);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> PurgeSubTableAsync(int rowId)
    {
        var anchorRow = await db.CustomRows.FindAsync(rowId);
        if (anchorRow is null)
        {
            return false;
        }

        return await PurgeTableInternalAsync(anchorRow.TaskItemId, rowId);
    }

    public async Task<bool> PurgeTableAsync(int taskId)
    {
        return await PurgeTableInternalAsync(taskId, null);
    }

    private async Task<bool> PurgeTableInternalAsync(int taskId, int? parentRowId)
    {
        var (columns, rows, allowed) = await LoadLatestTrashedTableAsync(taskId, parentRowId);
        if (columns is null || rows is null)
        {
            return false;
        }

        if (!allowed)
        {
            throw new ForbiddenException();
        }

        db.CustomColumns.RemoveRange(columns);
        db.CustomRows.RemoveRange(rows);
        await db.SaveChangesAsync();
        return true;
    }

    private async Task<(List<CustomColumn>? Columns, List<CustomRow>? Rows, bool Allowed)> LoadLatestTrashedTableAsync(int taskId, int? parentRowId)
    {
        var task = await db.Tasks
            .Include(t => t.Editors)
            .FirstOrDefaultAsync(t => t.Id == taskId);

        if (task is null)
        {
            return (null, null, false);
        }

        var rows = await db.CustomRows
            .Where(r => r.TaskItemId == taskId && r.ParentRowId == parentRowId && r.DeletedAt != null)
            .ToListAsync();

        if (rows.Count == 0)
        {
            return (null, null, false);
        }

        var latestDeletedAt = rows.Max(r => r.DeletedAt!.Value);
        rows = rows.Where(r => r.DeletedAt == latestDeletedAt).ToList();
        var columns = await db.CustomColumns
            .Where(c => c.TaskItemId == taskId && c.ParentRowId == parentRowId && c.DeletedAt == latestDeletedAt)
            .ToListAsync();

        var isAllowed = currentUser.IsAdmin ||
            task.CreatedByUserId == currentUser.UserId ||
            task.Editors.Any(e => e.Id == currentUser.UserId);

        return (columns, rows, isAllowed);
    }

    public async Task EmptyTrashAsync()
    {
        var items = await GetAllAsync();
        foreach (var item in items)
        {
            switch (item.Type)
            {
                case TrashItemType.Task:
                    await PurgeTaskAsync(item.Id);
                    break;
                case TrashItemType.RoutineWorkLog:
                    await PurgeWorkLogAsync(item.Id);
                    break;
                case TrashItemType.CustomSubTable:
                    await PurgeSubTableAsync(item.Id);
                    break;
                case TrashItemType.CustomTable:
                    await PurgeTableAsync(item.Id);
                    break;
                case TrashItemType.TaskGeneralNote:
                    await PurgeGeneralNoteAsync(item.Id);
                    break;
                case TrashItemType.TaskNote:
                    await PurgeLogNoteAsync(item.Id);
                    break;
            }
        }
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
}
