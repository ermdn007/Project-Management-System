using System.Linq.Expressions;
using Backend.Common;
using Backend.Data;
using Backend.Modules.ActivityLog;
using Backend.Modules.Auth;
using Backend.Modules.Tags;
using Backend.Modules.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.CustomTable;

public class CustomTableService(AppDbContext db, ICurrentUserService currentUser, ActivityLogService activityLog)
{
    private async Task<string> GetTaskTitleAsync(int taskId) =>
        await db.Tasks.Where(t => t.Id == taskId).Select(t => t.Title).FirstOrDefaultAsync() ?? "?";

    private static string TrimForLog(string? value) =>
        string.IsNullOrEmpty(value) ? "(boş)" : value.Length > 60 ? value[..60] + "…" : value;

    private async Task EnsureCanEditTaskAsync(int taskId)
    {
        if (currentUser.IsVisitor)
        {
            throw new ForbiddenException();
        }

        // Tam Yetki, Admin gibi her görevin tablosunu (sütun adı değiştirme dahil) tam
        // kontrol edebilir — canEditTask (frontend) zaten bunu varsayıyor, burada da
        // aynı kural geçerli olmalı ki "Düzenle" butonu her zaman gerçekten çalışsın.
        if (currentUser.IsAdmin || currentUser.IsFullAccess)
        {
            return;
        }

        // Çalışma Yetkisi: sadece kendi oluşturduğu ya da "Yetkilendir" listesine
        // eklendiği görevde satır/hücre düzenleyebilir. Editör olmak, o göreve özel yetki
        // vermek demektir — kullanıcının genel rolü değişmez, sadece bu görevde geçerlidir
        // (RoutineWorkLogService ile aynı kural). Sütun adı değiştirme ayrıca
        // EnsureCanRenameColumnsAsync ile kontrol edilir — editörün bu görevde hangi
        // seviyede (Tam Yetki/Çalışma Yetkisi) yetkilendirildiğine bakar.
        var task = await db.Tasks
            .Include(t => t.Editors)
            .Where(t => t.Id == taskId)
            .FirstOrDefaultAsync();

        var isCreator = task?.CreatedByUserId == currentUser.UserId;
        var isEditor = task?.Editors.Any(e => e.Id == currentUser.UserId) ?? false;

        if (!isCreator && !isEditor)
        {
            throw new ForbiddenException();
        }
    }

    // Sütun adı değiştirmek yapısal bir işlem: editör olarak Çalışma Yetkisi seviyesinde
    // yetkilendirilen biri hücre/satır düzenleyebilir ama sütun adına dokunamaz — bu
    // sadece Admin/Tam Yetki'de (ya da bu görevde Tam Yetki seviyesinde yetkilendirilmiş
    // bir editörde) mümkün. EnsureCanEditTaskAsync'in çağrıldığı, yani en azından
    // creator/editor olduğu zaten doğrulanmış olmalı.
    private async Task EnsureCanRenameColumnsAsync(int taskId)
    {
        if (currentUser.IsAdmin || currentUser.IsFullAccess)
        {
            return;
        }

        var task = await db.Tasks.FirstOrDefaultAsync(t => t.Id == taskId);
        if (task?.CreatedByUserId == currentUser.UserId)
        {
            return;
        }

        var grant = await db.TaskEditorGrants.FirstOrDefaultAsync(g => g.TaskItemId == taskId && g.UserId == currentUser.UserId);
        if (grant?.Role != Role.TamYetki)
        {
            throw new ForbiddenException();
        }
    }

    public async Task<CustomTableResponse?> GetForTaskAsync(int taskId)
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

        return await BuildTableResponseAsync(
            task.CustomTableName,
            c => c.TaskItemId == taskId && c.ParentRowId == null && c.DeletedAt == null,
            r => r.TaskItemId == taskId && r.ParentRowId == null && r.DeletedAt == null
        );
    }

    public async Task<CustomTableResponse?> GetSubTableAsync(int rowId)
    {
        var row = await db.CustomRows.FindAsync(rowId);
        if (row is null)
        {
            return null;
        }

        return await BuildTableResponseAsync(
            row.SubTableName,
            c => c.ParentRowId == rowId && c.DeletedAt == null,
            r => r.ParentRowId == rowId && r.DeletedAt == null
        );
    }

    public async Task<bool> SetTableNameAsync(int taskId, string? name)
    {
        var task = await db.Tasks.FirstOrDefaultAsync(t => t.Id == taskId && t.DeletedAt == null);
        if (task is null)
        {
            return false;
        }

        await EnsureCanEditTaskAsync(taskId);

        var oldName = task.CustomTableName;
        task.CustomTableName = name;
        activityLog.Log(currentUser.UserId, $"\"{task.Title}\" tablosunun adını \"{TrimForLog(oldName)}\" → \"{TrimForLog(name)}\" olarak değiştirdi.", ActivityCategory.Rename, taskId);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> SetSubTableNameAsync(int rowId, string? name)
    {
        var row = await db.CustomRows.FindAsync(rowId);
        if (row is null)
        {
            return false;
        }

        await EnsureCanEditTaskAsync(row.TaskItemId);

        var oldName = row.SubTableName;
        row.SubTableName = name;
        var taskTitle = await GetTaskTitleAsync(row.TaskItemId);
        activityLog.Log(currentUser.UserId, $"\"{taskTitle}\" tablosundaki bir alt tablonun adını \"{TrimForLog(oldName)}\" → \"{TrimForLog(name)}\" olarak değiştirdi.", ActivityCategory.Rename, row.TaskItemId);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteTableAsync(int taskId)
    {
        var taskExists = await db.Tasks.AnyAsync(t => t.Id == taskId && t.DeletedAt == null);
        if (!taskExists)
        {
            return false;
        }

        await EnsureCanEditTaskAsync(taskId);

        var taskTitle = await GetTaskTitleAsync(taskId);
        activityLog.Log(currentUser.UserId, $"\"{taskTitle}\" tablosunu sildi.", ActivityCategory.Delete, taskId);

        var now = DateTime.UtcNow;
        var columns = await db.CustomColumns.Where(c => c.TaskItemId == taskId && c.ParentRowId == null && c.DeletedAt == null).ToListAsync();
        var rows = await db.CustomRows.Where(r => r.TaskItemId == taskId && r.ParentRowId == null && r.DeletedAt == null).ToListAsync();
        foreach (var column in columns)
        {
            column.DeletedAt = now;
        }
        foreach (var row in rows)
        {
            row.DeletedAt = now;
        }
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteSubTableAsync(int rowId)
    {
        var parentRow = await db.CustomRows.FindAsync(rowId);
        if (parentRow is null)
        {
            return false;
        }

        await EnsureCanEditTaskAsync(parentRow.TaskItemId);

        var taskTitle = await GetTaskTitleAsync(parentRow.TaskItemId);
        activityLog.Log(currentUser.UserId, $"\"{taskTitle}\" tablosundaki bir alt tabloyu sildi.", ActivityCategory.Delete, parentRow.TaskItemId);

        var now = DateTime.UtcNow;
        var columns = await db.CustomColumns.Where(c => c.ParentRowId == rowId && c.DeletedAt == null).ToListAsync();
        var rows = await db.CustomRows.Where(r => r.ParentRowId == rowId && r.DeletedAt == null).ToListAsync();
        foreach (var column in columns)
        {
            column.DeletedAt = now;
        }
        foreach (var row in rows)
        {
            row.DeletedAt = now;
        }
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<CustomTableResponse?> CreateSubTableAsync(int rowId)
    {
        var row = await db.CustomRows.FindAsync(rowId);
        if (row is null)
        {
            return null;
        }

        await EnsureCanEditTaskAsync(row.TaskItemId);

        var alreadyExists = await db.CustomColumns.AnyAsync(c => c.ParentRowId == rowId && c.DeletedAt == null);
        if (!alreadyExists)
        {
            db.CustomColumns.Add(new CustomColumn { TaskItemId = row.TaskItemId, ParentRowId = rowId, Name = "", Order = 1 });
            db.CustomRows.Add(new CustomRow { TaskItemId = row.TaskItemId, ParentRowId = rowId, Order = 1 });
            await db.SaveChangesAsync();
        }

        return await GetSubTableAsync(rowId);
    }

    private async Task<CustomTableResponse> BuildTableResponseAsync(
        string? name,
        Expression<Func<CustomColumn, bool>> columnFilter,
        Expression<Func<CustomRow, bool>> rowFilter)
    {
        var columns = await db.CustomColumns.Where(columnFilter).OrderBy(c => c.Order).ToListAsync();
        var rows = await db.CustomRows.Where(rowFilter).OrderBy(r => r.Order).ToListAsync();
        var rowIds = rows.Select(r => r.Id).ToList();

        var cells = await db.CustomCells.Include(c => c.Tags).Where(c => rowIds.Contains(c.RowId)).ToListAsync();

        var rowIdsWithSubTable = await db.CustomColumns
            .Where(c => c.ParentRowId != null && rowIds.Contains(c.ParentRowId.Value) && c.DeletedAt == null)
            .Select(c => c.ParentRowId!.Value)
            .Distinct()
            .ToListAsync();

        var rowResponses = rows
            .Select(r => new RowResponse(
                r.Id,
                cells.Where(c => c.RowId == r.Id).ToDictionary(c => c.ColumnId, c => ToCellDto(c)),
                r.Color,
                rowIdsWithSubTable.Contains(r.Id)
            ))
            .ToList();

        return new CustomTableResponse(
            name,
            columns.Select(c => new ColumnResponse(c.Id, c.Name, c.Order, c.Color)).ToList(),
            rowResponses
        );
    }

    public async Task<ColumnResponse?> AddColumnAsync(int taskId, string name)
    {
        var taskExists = await db.Tasks.AnyAsync(t => t.Id == taskId && t.DeletedAt == null);
        if (!taskExists)
        {
            return null;
        }

        await EnsureCanEditTaskAsync(taskId);

        var taskTitle = await GetTaskTitleAsync(taskId);
        activityLog.Log(currentUser.UserId, $"\"{taskTitle}\" tablosuna \"{name}\" sütununu ekledi.", ActivityCategory.Create, taskId);

        return await AddColumnInternalAsync(taskId, null, name);
    }

    public async Task<ColumnResponse?> AddSubTableColumnAsync(int rowId, string name)
    {
        var row = await db.CustomRows.FindAsync(rowId);
        if (row is null)
        {
            return null;
        }

        await EnsureCanEditTaskAsync(row.TaskItemId);

        var taskTitle = await GetTaskTitleAsync(row.TaskItemId);
        activityLog.Log(currentUser.UserId, $"\"{taskTitle}\" tablosundaki alt tabloya \"{name}\" sütununu ekledi.", ActivityCategory.Create, row.TaskItemId);

        return await AddColumnInternalAsync(row.TaskItemId, rowId, name);
    }

    private async Task<ColumnResponse> AddColumnInternalAsync(int taskId, int? parentRowId, string name)
    {
        var maxOrder = await db.CustomColumns
            .Where(c => c.ParentRowId == parentRowId && (parentRowId != null || c.TaskItemId == taskId) && c.DeletedAt == null)
            .Select(c => (int?)c.Order)
            .MaxAsync() ?? 0;

        var column = new CustomColumn { TaskItemId = taskId, ParentRowId = parentRowId, Name = name, Order = maxOrder + 1 };
        db.CustomColumns.Add(column);
        await db.SaveChangesAsync();

        return new ColumnResponse(column.Id, column.Name, column.Order, column.Color);
    }

    public async Task<ColumnResponse?> RenameColumnAsync(int columnId, string name)
    {
        var column = await db.CustomColumns.FirstOrDefaultAsync(c => c.Id == columnId && c.DeletedAt == null);
        if (column is null)
        {
            return null;
        }

        await EnsureCanEditTaskAsync(column.TaskItemId);
        await EnsureCanRenameColumnsAsync(column.TaskItemId);

        var oldName = column.Name;
        column.Name = name;
        var taskTitle = await GetTaskTitleAsync(column.TaskItemId);
        activityLog.Log(currentUser.UserId, $"\"{taskTitle}\" tablosunda \"{oldName}\" sütununu \"{name}\" olarak yeniden adlandırdı.", ActivityCategory.Rename, column.TaskItemId);
        await db.SaveChangesAsync();

        return new ColumnResponse(column.Id, column.Name, column.Order, column.Color);
    }

    public async Task<ColumnResponse?> SetColumnColorAsync(int columnId, string? color)
    {
        var column = await db.CustomColumns.FirstOrDefaultAsync(c => c.Id == columnId && c.DeletedAt == null);
        if (column is null)
        {
            return null;
        }

        await EnsureCanEditTaskAsync(column.TaskItemId);

        var oldColor = column.Color;
        column.Color = color;
        var taskTitle = await GetTaskTitleAsync(column.TaskItemId);
        activityLog.Log(currentUser.UserId, $"\"{taskTitle}\" tablosunda \"{column.Name}\" sütununun rengini \"{TrimForLog(oldColor)}\" → \"{TrimForLog(color)}\" olarak değiştirdi.", ActivityCategory.Edit, column.TaskItemId);
        await db.SaveChangesAsync();

        return new ColumnResponse(column.Id, column.Name, column.Order, column.Color);
    }

    public async Task<bool> DeleteColumnAsync(int columnId)
    {
        var column = await db.CustomColumns.FirstOrDefaultAsync(c => c.Id == columnId && c.DeletedAt == null);
        if (column is null)
        {
            return false;
        }

        await EnsureCanEditTaskAsync(column.TaskItemId);

        var taskTitle = await GetTaskTitleAsync(column.TaskItemId);
        activityLog.Log(currentUser.UserId, $"\"{taskTitle}\" tablosundan \"{column.Name}\" sütununu sildi.", ActivityCategory.Delete, column.TaskItemId);

        db.CustomColumns.Remove(column);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<RowResponse?> AddRowAsync(int taskId)
    {
        var taskExists = await db.Tasks.AnyAsync(t => t.Id == taskId && t.DeletedAt == null);
        if (!taskExists)
        {
            return null;
        }

        await EnsureCanEditTaskAsync(taskId);

        var taskTitle = await GetTaskTitleAsync(taskId);
        activityLog.Log(currentUser.UserId, $"\"{taskTitle}\" tablosuna yeni satır ekledi.", ActivityCategory.Create, taskId);

        return await AddRowInternalAsync(taskId, null);
    }

    public async Task<RowResponse?> AddSubTableRowAsync(int rowId)
    {
        var row = await db.CustomRows.FindAsync(rowId);
        if (row is null)
        {
            return null;
        }

        await EnsureCanEditTaskAsync(row.TaskItemId);

        var taskTitle = await GetTaskTitleAsync(row.TaskItemId);
        activityLog.Log(currentUser.UserId, $"\"{taskTitle}\" tablosundaki alt tabloya yeni satır ekledi.", ActivityCategory.Create, row.TaskItemId);

        return await AddRowInternalAsync(row.TaskItemId, rowId);
    }

    private async Task<RowResponse> AddRowInternalAsync(int taskId, int? parentRowId)
    {
        var maxOrder = await db.CustomRows
            .Where(r => r.ParentRowId == parentRowId && (parentRowId != null || r.TaskItemId == taskId) && r.DeletedAt == null)
            .Select(r => (int?)r.Order)
            .MaxAsync() ?? 0;

        var row = new CustomRow { TaskItemId = taskId, ParentRowId = parentRowId, Order = maxOrder + 1 };
        db.CustomRows.Add(row);
        await db.SaveChangesAsync();

        return new RowResponse(row.Id, new Dictionary<int, CellDto>(), row.Color, false);
    }

    public async Task<bool> DeleteRowAsync(int rowId)
    {
        var row = await db.CustomRows.FirstOrDefaultAsync(r => r.Id == rowId && r.DeletedAt == null);
        if (row is null)
        {
            return false;
        }

        await EnsureCanEditTaskAsync(row.TaskItemId);

        var taskTitle = await GetTaskTitleAsync(row.TaskItemId);
        activityLog.Log(currentUser.UserId, $"\"{taskTitle}\" tablosundan bir satırı sildi.", ActivityCategory.Delete, row.TaskItemId);

        db.CustomRows.Remove(row);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<RowResponse?> SetRowColorAsync(int rowId, string? color)
    {
        var row = await db.CustomRows.FirstOrDefaultAsync(r => r.Id == rowId && r.DeletedAt == null);
        if (row is null)
        {
            return null;
        }

        await EnsureCanEditTaskAsync(row.TaskItemId);

        var oldColor = row.Color;
        row.Color = color;
        var taskTitle = await GetTaskTitleAsync(row.TaskItemId);
        activityLog.Log(currentUser.UserId, $"\"{taskTitle}\" tablosunda bir satırın rengini \"{TrimForLog(oldColor)}\" → \"{TrimForLog(color)}\" olarak değiştirdi.", ActivityCategory.Edit, row.TaskItemId);
        await db.SaveChangesAsync();

        var cells = await db.CustomCells
            .Include(c => c.Tags)
            .Where(c => c.RowId == rowId)
            .ToDictionaryAsync(c => c.ColumnId, c => ToCellDto(c));
        var hasSubTable = await db.CustomColumns.AnyAsync(c => c.ParentRowId == rowId && c.DeletedAt == null);

        return new RowResponse(row.Id, cells, row.Color, hasSubTable);
    }

    public async Task<bool> SetCellAsync(int rowId, int columnId, string? value)
    {
        var row = await db.CustomRows.FirstOrDefaultAsync(r => r.Id == rowId && r.DeletedAt == null);
        var column = await db.CustomColumns.FirstOrDefaultAsync(c => c.Id == columnId && c.DeletedAt == null);
        if (row is null || column is null)
        {
            return false;
        }

        await EnsureCanEditTaskAsync(row.TaskItemId);

        var cell = await db.CustomCells.FirstOrDefaultAsync(c => c.RowId == rowId && c.ColumnId == columnId);
        var oldValue = cell?.Value;
        if (cell is null)
        {
            db.CustomCells.Add(new CustomCell { RowId = rowId, ColumnId = columnId, Value = value });
        }
        else
        {
            cell.Value = value;
        }

        if (oldValue != value)
        {
            var taskTitle = await GetTaskTitleAsync(row.TaskItemId);
            var subTableSuffix = column.ParentRowId is not null ? " (alt tablo)" : "";
            activityLog.Log(
                currentUser.UserId,
                $"\"{taskTitle}\" tablosunda{subTableSuffix} \"{column.Name}\" hücresi \"{TrimForLog(oldValue)}\" → \"{TrimForLog(value)}\" olarak değiştirildi.",
                ActivityCategory.Edit,
                row.TaskItemId
            );
        }

        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> SetCellColorAsync(int rowId, int columnId, string? color)
    {
        var row = await db.CustomRows.FirstOrDefaultAsync(r => r.Id == rowId && r.DeletedAt == null);
        var column = await db.CustomColumns.FirstOrDefaultAsync(c => c.Id == columnId && c.DeletedAt == null);
        if (row is null || column is null)
        {
            return false;
        }

        await EnsureCanEditTaskAsync(row.TaskItemId);

        var cell = await db.CustomCells.FirstOrDefaultAsync(c => c.RowId == rowId && c.ColumnId == columnId);
        var oldColor = cell?.Color;
        if (cell is null)
        {
            db.CustomCells.Add(new CustomCell { RowId = rowId, ColumnId = columnId, Color = color });
        }
        else
        {
            cell.Color = color;
        }

        var taskTitle = await GetTaskTitleAsync(row.TaskItemId);
        activityLog.Log(
            currentUser.UserId,
            $"\"{taskTitle}\" tablosunda \"{column.Name}\" hücresinin rengini \"{TrimForLog(oldColor)}\" → \"{TrimForLog(color)}\" olarak değiştirdi.",
            ActivityCategory.Edit,
            row.TaskItemId
        );

        await db.SaveChangesAsync();
        return true;
    }

    public async Task<CellDto?> AddCellTagAsync(int rowId, int columnId, string rawName)
    {
        var name = NormalizeTagName(rawName);
        if (name is null)
        {
            return null;
        }

        var row = await db.CustomRows.FirstOrDefaultAsync(r => r.Id == rowId && r.DeletedAt == null);
        var column = await db.CustomColumns.FirstOrDefaultAsync(c => c.Id == columnId && c.DeletedAt == null);
        if (row is null || column is null)
        {
            return null;
        }

        await EnsureCanEditTaskAsync(row.TaskItemId);

        var cell = await db.CustomCells.Include(c => c.Tags).FirstOrDefaultAsync(c => c.RowId == rowId && c.ColumnId == columnId);
        if (cell is null)
        {
            cell = new CustomCell { RowId = rowId, ColumnId = columnId };
            db.CustomCells.Add(cell);
        }

        var tag = await GetOrCreateTagAsync(name);
        if (cell.Tags.All(t => t.Id != tag.Id))
        {
            cell.Tags.Add(tag);
            var taskTitle = await GetTaskTitleAsync(row.TaskItemId);
            activityLog.Log(currentUser.UserId, $"\"{taskTitle}\" tablosunda \"{column.Name}\" hücresine \"{tag.Name}\" etiketini ekledi.", ActivityCategory.Edit, row.TaskItemId);
        }

        await db.SaveChangesAsync();
        return ToCellDto(cell);
    }

    public async Task<CellDto?> RemoveCellTagAsync(int rowId, int columnId, int tagId)
    {
        var row = await db.CustomRows.FirstOrDefaultAsync(r => r.Id == rowId && r.DeletedAt == null);
        if (row is null)
        {
            return null;
        }

        await EnsureCanEditTaskAsync(row.TaskItemId);

        var cell = await db.CustomCells.Include(c => c.Tags).FirstOrDefaultAsync(c => c.RowId == rowId && c.ColumnId == columnId);
        if (cell is null)
        {
            return null;
        }

        var tag = cell.Tags.FirstOrDefault(t => t.Id == tagId);
        if (tag is not null)
        {
            cell.Tags.Remove(tag);
            var columnName = await db.CustomColumns.Where(c => c.Id == columnId).Select(c => c.Name).FirstOrDefaultAsync() ?? "?";
            var taskTitle = await GetTaskTitleAsync(row.TaskItemId);
            activityLog.Log(currentUser.UserId, $"\"{taskTitle}\" tablosunda \"{columnName}\" hücresinden \"{tag.Name}\" etiketini kaldırdı.", ActivityCategory.Edit, row.TaskItemId);
            await db.SaveChangesAsync();
        }

        return ToCellDto(cell);
    }

    // Tag names are free-form and reused across the whole system (that's what makes the
    // tag report meaningful), so lookup is case-insensitive on the "@name" form and a
    // matching tag is reused instead of creating a duplicate.
    private async Task<Tag> GetOrCreateTagAsync(string name)
    {
        var lowerName = name.ToLowerInvariant();

        // Restoring a table can create several cells that reference the same brand-new tag
        // name in one batch, before any of them are saved — check pending adds first so we
        // don't insert duplicate rows that then collide on the unique Name index.
        var pending = db.ChangeTracker.Entries<Tag>()
            .Select(e => e.Entity)
            .FirstOrDefault(t => t.Name.ToLowerInvariant() == lowerName);
        if (pending is not null)
        {
            return pending;
        }

        var tag = await db.Tags.FirstOrDefaultAsync(t => t.Name.ToLower() == lowerName);
        if (tag is not null)
        {
            return tag;
        }

        tag = new Tag { Name = name, Color = PickTagColor(name), CreatedByUserId = currentUser.UserId };
        db.Tags.Add(tag);
        return tag;
    }

    private static string? NormalizeTagName(string raw)
    {
        var trimmed = raw.Trim();
        if (trimmed.Length == 0)
        {
            return null;
        }

        return trimmed.StartsWith('@') ? trimmed : $"@{trimmed}";
    }

    private static readonly string[] TagColorPalette =
    [
        "#fca5a5", "#fdba74", "#fcd34d", "#fde047", "#bef264", "#86efac", "#6ee7b7",
        "#5eead4", "#67e8f9", "#7dd3fc", "#93c5fd", "#a5b4fc", "#c4b5fd", "#d8b4fe",
        "#f0abfc", "#f9a8d4", "#fda4af",
    ];

    private static string PickTagColor(string name)
    {
        var sum = name.Sum(c => c);
        return TagColorPalette[sum % TagColorPalette.Length];
    }

    private static CellDto ToCellDto(CustomCell cell) =>
        new(cell.Value, cell.Color, cell.Tags.Select(t => new TagDto(t.Id, t.Name, t.Color)).ToList());

    public async Task<bool> ReorderColumnsAsync(int taskId, List<int> ids)
    {
        await EnsureCanEditTaskAsync(taskId);

        var columns = await db.CustomColumns.Where(c => c.TaskItemId == taskId && c.DeletedAt == null).ToListAsync();
        var columnsById = columns.ToDictionary(c => c.Id);

        var order = 1;
        foreach (var id in ids)
        {
            if (columnsById.TryGetValue(id, out var column))
            {
                column.Order = order++;
            }
        }

        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ReorderRowsAsync(int taskId, List<int> ids)
    {
        await EnsureCanEditTaskAsync(taskId);

        var rows = await db.CustomRows.Where(r => r.TaskItemId == taskId && r.DeletedAt == null).ToListAsync();
        var rowsById = rows.ToDictionary(r => r.Id);

        var order = 1;
        foreach (var id in ids)
        {
            if (rowsById.TryGetValue(id, out var row))
            {
                row.Order = order++;
            }
        }

        await db.SaveChangesAsync();
        return true;
    }

    public async Task<CustomTableResponse?> RestoreAsync(int taskId, RestoreTableRequest request)
    {
        var taskExists = await db.Tasks.AnyAsync(t => t.Id == taskId && t.DeletedAt == null);
        if (!taskExists)
        {
            return null;
        }

        await EnsureCanEditTaskAsync(taskId);
        EnsureWithinLimits(request);

        var taskTitle = await GetTaskTitleAsync(taskId);
        activityLog.Log(currentUser.UserId, $"\"{taskTitle}\" tablosunu önceki bir haline geri aldı (undo).", ActivityCategory.Edit, taskId);

        await RestoreInternalAsync(taskId, null, request);
        return await GetForTaskAsync(taskId);
    }

    public async Task<CustomTableResponse?> ImportAsync(int taskId, string? fileName, RestoreTableRequest request)
    {
        var taskExists = await db.Tasks.AnyAsync(t => t.Id == taskId && t.DeletedAt == null);
        if (!taskExists)
        {
            return null;
        }

        await EnsureCanEditTaskAsync(taskId);
        EnsureWithinLimits(request);

        var taskTitle = await GetTaskTitleAsync(taskId);
        var fileSuffix = string.IsNullOrWhiteSpace(fileName) ? "" : $" (\"{fileName}\")";
        activityLog.Log(currentUser.UserId, $"\"{taskTitle}\" tablosunu Excel dosyasından içe aktardı{fileSuffix}.", ActivityCategory.Import, taskId);

        await RestoreInternalAsync(taskId, null, request);
        return await GetForTaskAsync(taskId);
    }

    public async Task<bool> LogExportAsync(int taskId, string? fileName)
    {
        var taskExists = await db.Tasks.AnyAsync(t => t.Id == taskId && t.DeletedAt == null);
        if (!taskExists)
        {
            return false;
        }

        var taskTitle = await GetTaskTitleAsync(taskId);
        var fileSuffix = string.IsNullOrWhiteSpace(fileName) ? "" : $" (\"{fileName}\")";
        activityLog.Log(currentUser.UserId, $"\"{taskTitle}\" tablosunu Excel olarak dışa aktardı{fileSuffix}.", ActivityCategory.Export, taskId);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<CustomTableResponse?> RestoreSubTableAsync(int rowId, RestoreTableRequest request)
    {
        var row = await db.CustomRows.FindAsync(rowId);
        if (row is null)
        {
            return null;
        }

        await EnsureCanEditTaskAsync(row.TaskItemId);
        EnsureWithinLimits(request);

        var taskTitle = await GetTaskTitleAsync(row.TaskItemId);
        activityLog.Log(currentUser.UserId, $"\"{taskTitle}\" tablosundaki alt tabloyu önceki bir haline geri aldı (undo).", ActivityCategory.Edit, row.TaskItemId);

        await RestoreInternalAsync(row.TaskItemId, rowId, request);
        return await GetSubTableAsync(rowId);
    }

    // Size caps for whole-table replacement (Excel import, undo). The client checks too, but only
    // this check protects the server: the request body is otherwise capped only by Kestrel (~30 MB).
    public const int MaxRestoreRows = 5_000;
    public const int MaxRestoreColumns = 100;
    public const int MaxRestoreTextLength = 2_000;

    private static void EnsureWithinLimits(RestoreTableRequest request)
    {
        if (request.Columns.Count > MaxRestoreColumns)
        {
            throw new ValidationException(
                "table.tooManyColumns",
                $"A table can have at most {MaxRestoreColumns} columns.",
                new { max = MaxRestoreColumns });
        }

        if (request.Rows.Count > MaxRestoreRows)
        {
            throw new ValidationException(
                "table.tooManyRows",
                $"A table can have at most {MaxRestoreRows} rows.",
                new { max = MaxRestoreRows });
        }

        var tooLongName = request.Columns.Any(c => (c.Name?.Length ?? 0) > MaxRestoreTextLength);
        var tooLongCell = request.Rows.Any(r => r.Cells.Any(cell => (cell.Value?.Length ?? 0) > MaxRestoreTextLength));
        if (tooLongName || tooLongCell)
        {
            throw new ValidationException(
                "table.textTooLong",
                $"Cell and column names can be at most {MaxRestoreTextLength} characters.",
                new { max = MaxRestoreTextLength });
        }
    }

    private async Task RestoreInternalAsync(int taskId, int? parentRowId, RestoreTableRequest request)
    {
        var existingColumns = await db.CustomColumns
            .Where(c => c.ParentRowId == parentRowId && (parentRowId != null || c.TaskItemId == taskId) && c.DeletedAt == null)
            .ToListAsync();
        var existingRows = await db.CustomRows
            .Where(r => r.ParentRowId == parentRowId && (parentRowId != null || r.TaskItemId == taskId) && r.DeletedAt == null)
            .ToListAsync();

        // Columns have no dependent data of their own, so a full replace is fine.
        db.CustomColumns.RemoveRange(existingColumns);
        var newColumns = request.Columns
            .Select((c, index) => new CustomColumn { TaskItemId = taskId, ParentRowId = parentRowId, Name = c.Name, Order = index + 1, Color = c.Color })
            .ToList();
        db.CustomColumns.AddRange(newColumns);

        // Rows may own a sub-table (via ParentRowId), so identity is preserved whenever the
        // snapshot still refers to a row that exists — otherwise undoing an unrelated change
        // would cascade-delete an unrelated sub-table hanging off that row.
        var existingRowsById = existingRows.ToDictionary(r => r.Id);
        var keptRowIds = new HashSet<int>();
        var resolvedRows = new List<CustomRow>();

        foreach (var rowDto in request.Rows)
        {
            if (rowDto.Id is int existingId && existingRowsById.TryGetValue(existingId, out var existingRow))
            {
                existingRow.Color = rowDto.Color;
                keptRowIds.Add(existingId);
                resolvedRows.Add(existingRow);
            }
            else
            {
                var newRow = new CustomRow { TaskItemId = taskId, ParentRowId = parentRowId, Color = rowDto.Color };
                db.CustomRows.Add(newRow);
                resolvedRows.Add(newRow);
            }
        }

        var rowsToDelete = existingRows.Where(r => !keptRowIds.Contains(r.Id)).ToList();
        db.CustomRows.RemoveRange(rowsToDelete);

        for (var i = 0; i < resolvedRows.Count; i++)
        {
            resolvedRows[i].Order = i + 1;
        }

        await db.SaveChangesAsync();

        // Old cells were already removed via the column cascade above, so every resolved row
        // (kept or newly created) gets its cells re-inserted fresh against the new columns.
        for (var rowIndex = 0; rowIndex < request.Rows.Count; rowIndex++)
        {
            var cells = request.Rows[rowIndex].Cells;
            for (var colIndex = 0; colIndex < cells.Count && colIndex < newColumns.Count; colIndex++)
            {
                var cell = cells[colIndex];
                var tagNames = cell.TagNames ?? [];
                if (string.IsNullOrEmpty(cell.Value) && cell.Color is null && tagNames.Count == 0)
                {
                    continue;
                }

                var newCell = new CustomCell
                {
                    RowId = resolvedRows[rowIndex].Id,
                    ColumnId = newColumns[colIndex].Id,
                    Value = cell.Value,
                    Color = cell.Color,
                };
                db.CustomCells.Add(newCell);

                foreach (var rawName in tagNames)
                {
                    var name = NormalizeTagName(rawName);
                    if (name is null)
                    {
                        continue;
                    }

                    var tag = await GetOrCreateTagAsync(name);
                    if (newCell.Tags.All(t => t.Id != tag.Id))
                    {
                        newCell.Tags.Add(tag);
                    }
                }
            }
        }

        await db.SaveChangesAsync();
    }
}
