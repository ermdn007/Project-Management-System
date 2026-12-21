using Backend.Common;
using Backend.Data;
using Backend.Modules.ActivityLog;
using Backend.Modules.Auth;
using Backend.Modules.CustomTable;
using Backend.Modules.Notifications;
using Backend.Modules.Users;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.Tasks;

public class InvalidStatusException : Exception;

public class InvalidParentTaskException : Exception;

public class TasksService(AppDbContext db, ICurrentUserService currentUser, NotificationService notificationService, ActivityLogService activityLog)
{
    public async Task<List<TaskResponse>> GetAllAsync(bool includeSubtasks = false)
    {
        var query = db.Tasks
            .Include(t => t.Status)
            .Include(t => t.Assignees)
            .Include(t => t.Requester)
            .Include(t => t.Editors)
            .Include(t => t.EditorGrants).ThenInclude(g => g.User)
            .Include(t => t.ResolvedBy)
            .Include(t => t.ReopenedBy)
            .Include(t => t.Resolutions).ThenInclude(r => r.User)
            .Where(t => t.DeletedAt == null)
            .AsQueryable();

        if (!includeSubtasks)
        {
            query = query.Where(t => t.ParentTaskId == null);
        }

        if (!currentUser.IsAdmin)
        {
            query = query.Where(TaskVisibility.VisibleTo(currentUser.UserId));
        }

        var tasks = await query.OrderByDescending(t => t.CreatedAt).ToListAsync();

        return tasks.Select(ToResponse).ToList();
    }

    public async Task<TaskResponse?> GetByIdAsync(int id)
    {
        var task = await db.Tasks
            .Include(t => t.Status)
            .Include(t => t.Assignees)
            .Include(t => t.Requester)
            .Include(t => t.Editors)
            .Include(t => t.EditorGrants).ThenInclude(g => g.User)
            .Include(t => t.ResolvedBy)
            .Include(t => t.ReopenedBy)
            .Include(t => t.Resolutions).ThenInclude(r => r.User)
            .FirstOrDefaultAsync(t => t.Id == id && t.DeletedAt == null);

        if (task is null)
        {
            return null;
        }

        var canView = IsDirectlyVisible(task) || await HasVisibleChildAsync(task.Id);

        return canView ? ToResponse(task) : null;
    }

    public async Task<List<TaskResponse>?> GetSubTasksAsync(int parentId)
    {
        var parent = await db.Tasks
            .Include(t => t.Assignees)
            .Include(t => t.Editors)
            .Include(t => t.EditorGrants).ThenInclude(g => g.User)
            .FirstOrDefaultAsync(t => t.Id == parentId && t.DeletedAt == null);

        if (parent is null)
        {
            return null;
        }

        var canViewParent = IsDirectlyVisible(parent) || await HasVisibleChildAsync(parent.Id);
        if (!canViewParent)
        {
            return null;
        }

        var query = db.Tasks
            .Include(t => t.Status)
            .Include(t => t.Assignees)
            .Include(t => t.Requester)
            .Include(t => t.Editors)
            .Include(t => t.EditorGrants).ThenInclude(g => g.User)
            .Include(t => t.ResolvedBy)
            .Include(t => t.ReopenedBy)
            .Include(t => t.Resolutions).ThenInclude(r => r.User)
            .Where(t => t.ParentTaskId == parentId && t.DeletedAt == null)
            .AsQueryable();

        if (!currentUser.IsAdmin)
        {
            query = query.Where(TaskVisibility.VisibleTo(currentUser.UserId));
        }

        var subtasks = await query.OrderByDescending(t => t.CreatedAt).ToListAsync();
        return subtasks.Select(ToResponse).ToList();
    }

    private bool IsDirectlyVisible(TaskItem task) =>
        currentUser.IsAdmin || TaskVisibility.IsVisibleTo(task, currentUser.UserId);

    private async Task<bool> HasVisibleChildAsync(int taskId)
    {
        if (currentUser.IsAdmin)
        {
            return await db.Tasks.AnyAsync(c => c.ParentTaskId == taskId && c.DeletedAt == null);
        }

        return await db.Tasks
            .Where(c => c.ParentTaskId == taskId && c.DeletedAt == null)
            .Where(TaskVisibility.VisibleTo(currentUser.UserId))
            .AnyAsync();
    }

    // Bir "Yetkilendir" ataması sadece Tam Yetki veya Çalışma Yetkisi seviyesinde olabilir
    // — bu, kullanıcının o görevde alacağı yetki seviyesidir, genel rolüyle karıştırılmamalı.
    private static List<EditorGrantDto> ValidateEditorGrants(List<EditorGrantDto>? grants)
    {
        if (grants is not { Count: > 0 })
        {
            return [];
        }

        foreach (var grant in grants)
        {
            if (grant.Role != Role.TamYetki && grant.Role != Role.CalismaYetkisi)
            {
                throw new ValidationException("task.grantRoleInvalid", "Authorization must be either Full Access or Work Access.");
            }
        }

        return grants.GroupBy(g => g.UserId).Select(g => g.Last()).ToList();
    }

    private static void RequireTitle(string? title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ValidationException("task.titleRequired", "Title cannot be empty.");
        }
    }

    public async Task<TaskResponse?> CreateAsync(CreateTaskRequest request)
    {
        if (!currentUser.CanManageContent)
        {
            throw new ForbiddenException();
        }

        // Özel (private) görev/proje kategorisi sadece Admin tarafından açılabilir —
        // görünürlüğü kısıtlayan bir ayar olduğu için Tam Yetki dahil kimse başkası
        // adına bunu işaretleyemez.
        if (request.IsPrivate && !currentUser.IsAdmin)
        {
            throw new ForbiddenException();
        }

        RequireTitle(request.Title);

        var status = await db.Statuses.FindAsync(request.StatusId);
        if (status is null)
        {
            return null;
        }

        TaskItem? parent = null;
        if (request.ParentTaskId is int parentId)
        {
            parent = await db.Tasks.FirstOrDefaultAsync(t => t.Id == parentId && t.DeletedAt == null);
            if (parent is null)
            {
                throw new InvalidParentTaskException();
            }

            if (!currentUser.IsAdmin && parent.CreatedByUserId != currentUser.UserId)
            {
                throw new ForbiddenException();
            }
        }

        var assignees = await db.Users
            .Where(u => request.AssigneeUserIds.Contains(u.Id))
            .ToListAsync();

        var editorGrantRequests = ValidateEditorGrants(request.EditorGrants);
        var editorUserIds = editorGrantRequests.Select(g => g.UserId).ToList();
        var editors = editorUserIds.Count > 0
            ? await db.Users.Where(u => editorUserIds.Contains(u.Id)).ToListAsync()
            : new List<User>();

        var task = new TaskItem
        {
            Title = request.Title,
            StatusId = request.StatusId,
            Priority = request.Priority,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Assignees = assignees,
            Editors = editors,
            CreatedByUserId = currentUser.UserId,
            ParentTaskId = request.ParentTaskId,
            IsRoutine = request.IsRoutine,
            Description = request.Description,
            DutyDescription = request.DutyDescription,
            RequesterUserId = request.IsRoutine ? currentUser.UserId : null,
            IsPrivate = request.IsPrivate,
        };

        db.Tasks.Add(task);
        await db.SaveChangesAsync();

        if (task.RequesterUserId is int requesterId)
        {
            task.Requester = await db.Users.FindAsync(requesterId);
        }

        if (!request.IsRoutine)
        {
            db.CustomColumns.Add(new CustomColumn { TaskItemId = task.Id, Name = "", Order = 1 });
            db.CustomRows.Add(new CustomRow { TaskItemId = task.Id, Order = 1 });
        }

        var editorsById = editors.ToDictionary(e => e.Id);
        foreach (var grant in editorGrantRequests)
        {
            if (!editorsById.TryGetValue(grant.UserId, out var editorUser))
            {
                continue;
            }

            // Sadece Add yeterli: task da izlenen bir varlık olduğundan EF Core'un ilişki
            // "fixup"ı bu satırı otomatik olarak task.EditorGrants'e de ekliyor — ayrıca
            // elle eklemek (önceki haliyle olduğu gibi) koleksiyonda çift kayda yol açıyordu.
            db.TaskEditorGrants.Add(new TaskEditorGrant { TaskItemId = task.Id, UserId = grant.UserId, Role = grant.Role, User = editorUser });
        }

        var itemLabel = task.IsRoutine ? "günlük görev" : "görev";
        // Özel görevde atandığını/yetkilendirildiğini bilmek daha önemli: sadece bu kişiler
        // görebiliyor, bu yüzden bildirim metninde ayrıca belirtiliyor.
        var privateSuffix = task.IsPrivate ? " (özel — sadece seçilenler görebilir)" : "";
        var assigneeRecipientIds = assignees.Select(a => a.Id).Where(aid => aid != currentUser.UserId);
        notificationService.NotifyMany(assigneeRecipientIds, $"\"{task.Title}\" {itemLabel}ine atandınız{privateSuffix}.", NotificationCategory.Assignment, task.Id);

        if (editors.Count > 0)
        {
            var editorRecipientIds = editors.Select(e => e.Id).Where(eid => eid != currentUser.UserId);
            notificationService.NotifyMany(editorRecipientIds, $"\"{task.Title}\" {itemLabel}inde düzenleme yetkisi verildi{privateSuffix}.", NotificationCategory.Permission, task.Id);
        }

        if (parent is not null && parent.CreatedByUserId is int parentOwnerId && parentOwnerId != currentUser.UserId)
        {
            notificationService.Notify(parentOwnerId, $"\"{parent.Title}\" projesine yeni bir alt proje eklendi: \"{task.Title}\"", NotificationCategory.Create, parent.Id);
        }

        activityLog.Log(currentUser.UserId, $"\"{task.Title}\" {itemLabel}ini oluşturdu.", ActivityCategory.Create, task.Id);

        await db.SaveChangesAsync();

        task.Status = status;
        return ToResponse(task);
    }

    public async Task<TaskResponse?> UpdateAsync(int id, UpdateTaskRequest request)
    {
        var task = await db.Tasks
            .Include(t => t.Status)
            .Include(t => t.Assignees)
            .Include(t => t.Requester)
            .Include(t => t.Editors)
            .Include(t => t.EditorGrants).ThenInclude(g => g.User)
            .Include(t => t.ResolvedBy)
            .Include(t => t.ReopenedBy)
            .Include(t => t.Resolutions).ThenInclude(r => r.User)
            .FirstOrDefaultAsync(t => t.Id == id && t.DeletedAt == null);

        if (task is null)
        {
            return null;
        }

        // Görev detaylarını (başlık/tarih/öncelik/açıklama vb.) tam olarak düzenleme yetkisi:
        // Admin ve Tam Yetki her zaman; başka herkes sadece kendi oluşturduğu ya da bu
        // görevde "Yetkilendir" ile editör yapıldığı görevlerde (hangi seviyede
        // yetkilendirildiği önemli değil — ikisi de görev detaylarını düzenleyebilir,
        // seviye farkı sadece Özel Tablo'da sütun adı değiştirmede devreye giriyor).
        var canEditFull = currentUser.IsAdmin || currentUser.IsFullAccess ||
            task.CreatedByUserId == currentUser.UserId ||
            task.Editors.Any(e => e.Id == currentUser.UserId);

        if (!canEditFull)
        {
            var isAssignee = task.Assignees.Any(a => a.Id == currentUser.UserId);
            var onlyStatusChanged = !currentUser.IsVisitor && task.IsRoutine && isAssignee &&
                request.Title == task.Title &&
                request.Priority == task.Priority &&
                request.StartDate == task.StartDate &&
                request.EndDate == task.EndDate &&
                request.AssigneeUserIds.OrderBy(x => x).SequenceEqual(task.Assignees.Select(a => a.Id).OrderBy(x => x)) &&
                request.RequesterUserId == task.RequesterUserId &&
                request.Description == task.Description &&
                request.DutyDescription == task.DutyDescription;

            if (!onlyStatusChanged)
            {
                throw new ForbiddenException();
            }
        }

        RequireTitle(request.Title);

        var status = await db.Statuses.FindAsync(request.StatusId);
        if (status is null)
        {
            throw new InvalidStatusException();
        }

        var previousAssigneeIds = task.Assignees.Select(a => a.Id).ToHashSet();
        var previousAssignees = task.Assignees.ToList();

        var assignees = await db.Users
            .Where(u => request.AssigneeUserIds.Contains(u.Id))
            .ToListAsync();

        var oldTitle = task.Title;
        var oldStatusName = task.Status?.Name;
        var oldPriority = task.Priority;
        var oldStartDate = task.StartDate;
        var oldEndDate = task.EndDate;
        var oldDescription = task.Description;
        var oldDutyDescription = task.DutyDescription;
        var oldRequesterUserId = task.RequesterUserId;

        task.Title = request.Title;
        task.StatusId = request.StatusId;
        task.Status = status;
        task.Priority = request.Priority;
        task.StartDate = request.StartDate;
        task.EndDate = request.EndDate;
        task.Assignees.Clear();
        foreach (var assignee in assignees)
        {
            task.Assignees.Add(assignee);
        }

        task.RequesterUserId = request.RequesterUserId;
        task.Requester = request.RequesterUserId is int requesterId
            ? await db.Users.FindAsync(requesterId)
            : null;
        task.Description = request.Description;
        task.DutyDescription = request.DutyDescription;

        var itemLabel = task.IsRoutine ? "günlük görev" : "görev";
        var newlyAddedIds = assignees
            .Select(a => a.Id)
            .Where(aid => !previousAssigneeIds.Contains(aid) && aid != currentUser.UserId);
        notificationService.NotifyMany(newlyAddedIds, $"\"{task.Title}\" {itemLabel}ine atandınız.", NotificationCategory.Assignment, task.Id);

        LogTaskUpdateDiff(task, itemLabel, oldTitle, oldStatusName, oldPriority, oldStartDate, oldEndDate,
            oldDescription, oldDutyDescription, oldRequesterUserId, previousAssigneeIds, previousAssignees, assignees);

        await db.SaveChangesAsync();
        return ToResponse(task);
    }

    private static string FormatDate(DateOnly? date) => date?.ToString("yyyy-MM-dd") ?? "(yok)";

    private void LogTaskUpdateDiff(
        TaskItem task, string itemLabel, string oldTitle, string? oldStatusName, Priority oldPriority,
        DateOnly? oldStartDate, DateOnly? oldEndDate, string? oldDescription, string? oldDutyDescription,
        int? oldRequesterUserId, HashSet<int> previousAssigneeIds, List<User> previousAssignees, List<User> newAssignees)
    {
        var changes = new List<string>();
        var statusChanged = oldStatusName != task.Status?.Name;

        if (oldTitle != task.Title) changes.Add($"Başlık: \"{oldTitle}\" → \"{task.Title}\"");
        if (statusChanged) changes.Add($"Durum: \"{oldStatusName}\" → \"{task.Status?.Name}\"");
        if (oldPriority != task.Priority) changes.Add($"Öncelik: \"{oldPriority}\" → \"{task.Priority}\"");
        if (oldStartDate != task.StartDate) changes.Add($"Başlangıç Tarihi: \"{FormatDate(oldStartDate)}\" → \"{FormatDate(task.StartDate)}\"");
        if (oldEndDate != task.EndDate) changes.Add($"Bitiş Tarihi: \"{FormatDate(oldEndDate)}\" → \"{FormatDate(task.EndDate)}\"");
        if (oldDescription != task.Description) changes.Add("Açıklama güncellendi");
        if (oldDutyDescription != task.DutyDescription) changes.Add("Görev tanımı güncellendi");
        if (oldRequesterUserId != task.RequesterUserId) changes.Add("Talep eden değişti");

        var newAssigneeIds = newAssignees.Select(a => a.Id).ToHashSet();
        if (!previousAssigneeIds.SetEquals(newAssigneeIds))
        {
            var oldNames = previousAssignees.Count > 0 ? string.Join(", ", previousAssignees.Select(DisplayName)) : "(yok)";
            var newNames = newAssignees.Count > 0 ? string.Join(", ", newAssignees.Select(DisplayName)) : "(yok)";
            changes.Add($"Sorumlular: \"{oldNames}\" → \"{newNames}\"");
        }

        if (changes.Count > 0)
        {
            // A status change is usually the most notable part of an edit, so it wins the
            // category even when other fields changed in the same save.
            var category = statusChanged ? ActivityCategory.Status : ActivityCategory.Edit;
            activityLog.Log(currentUser.UserId, $"\"{task.Title}\" {itemLabel}inde şunları değiştirdi: {string.Join("; ", changes)}.", category, task.Id);
        }
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var task = await db.Tasks.FirstOrDefaultAsync(t => t.Id == id && t.DeletedAt == null);
        if (task is null)
        {
            return false;
        }

        if (!currentUser.IsAdmin && !currentUser.IsFullAccess && task.CreatedByUserId != currentUser.UserId)
        {
            throw new ForbiddenException();
        }

        var itemLabel = task.IsRoutine ? "günlük görevi" : "görevi";
        activityLog.Log(currentUser.UserId, $"\"{task.Title}\" {itemLabel}ni sildi.", ActivityCategory.Delete, task.Id);

        await SoftDeleteRecursiveAsync(task);
        await db.SaveChangesAsync();
        return true;
    }

    private async Task SoftDeleteRecursiveAsync(TaskItem task)
    {
        task.DeletedAt = DateTime.UtcNow;
        task.DeletedByUserId = currentUser.UserId;

        var children = await db.Tasks.Where(t => t.ParentTaskId == task.Id && t.DeletedAt == null).ToListAsync();
        foreach (var child in children)
        {
            await SoftDeleteRecursiveAsync(child);
        }
    }

    public async Task<TaskResponse?> SetEditorsAsync(int id, SetTaskEditorsRequest request)
    {
        var task = await db.Tasks
            .Include(t => t.Status)
            .Include(t => t.Assignees)
            .Include(t => t.Requester)
            .Include(t => t.Editors)
            .Include(t => t.EditorGrants).ThenInclude(g => g.User)
            .Include(t => t.ResolvedBy)
            .Include(t => t.ReopenedBy)
            .Include(t => t.Resolutions).ThenInclude(r => r.User)
            .FirstOrDefaultAsync(t => t.Id == id && t.DeletedAt == null);

        if (task is null)
        {
            return null;
        }

        var editorGrantRequests = ValidateEditorGrants(request.EditorGrants);
        var editorUserIds = editorGrantRequests.Select(g => g.UserId).ToList();
        var editors = editorUserIds.Count > 0
            ? await db.Users.Where(u => editorUserIds.Contains(u.Id)).ToListAsync()
            : new List<User>();

        var previousEditorIds = task.Editors.Select(e => e.Id).ToHashSet();

        task.Editors.Clear();
        foreach (var editor in editors)
        {
            task.Editors.Add(editor);
        }

        var oldGrants = await db.TaskEditorGrants.Where(g => g.TaskItemId == id).ToListAsync();
        db.TaskEditorGrants.RemoveRange(oldGrants);
        task.EditorGrants.Clear();
        var editorsById = editors.ToDictionary(e => e.Id);
        foreach (var grant in editorGrantRequests)
        {
            if (!editorsById.TryGetValue(grant.UserId, out var editorUser))
            {
                continue;
            }

            // EF Core'un ilişki fixup'ı bunu task.EditorGrants'e otomatik ekliyor (bkz. CreateAsync'teki not).
            db.TaskEditorGrants.Add(new TaskEditorGrant { TaskItemId = id, UserId = grant.UserId, Role = grant.Role, User = editorUser });
        }

        var newlyAddedIds = editors.Select(e => e.Id).Where(eid => !previousEditorIds.Contains(eid) && eid != currentUser.UserId);
        notificationService.NotifyMany(newlyAddedIds, $"\"{task.Title}\" görevinde düzenleme yetkisi verildi.", NotificationCategory.Permission, task.Id);

        if (!previousEditorIds.SetEquals(editors.Select(e => e.Id)))
        {
            activityLog.Log(currentUser.UserId, $"\"{task.Title}\" görevinin düzenleme yetkilerini güncelledi.", ActivityCategory.Edit, task.Id);
        }

        await db.SaveChangesAsync();
        return ToResponse(task);
    }

    public async Task<TaskResponse?> SetMyResolutionAsync(int id, SetMyResolutionRequest request)
    {
        var task = await db.Tasks
            .Include(t => t.Status)
            .Include(t => t.Assignees)
            .Include(t => t.Requester)
            .Include(t => t.Editors)
            .Include(t => t.EditorGrants).ThenInclude(g => g.User)
            .Include(t => t.ResolvedBy)
            .Include(t => t.ReopenedBy)
            .Include(t => t.Resolutions).ThenInclude(r => r.User)
            .FirstOrDefaultAsync(t => t.Id == id && t.DeletedAt == null);

        if (task is null || !task.IsRoutine)
        {
            return null;
        }

        if (!task.Assignees.Any(a => a.Id == currentUser.UserId))
        {
            throw new ForbiddenException();
        }

        if (request.IsResolved && !currentUser.IsAdmin && string.IsNullOrWhiteSpace(request.Report))
        {
            throw new ValidationException("report.required", "A report is required.");
        }

        var myResolution = task.Resolutions.FirstOrDefault(r => r.UserId == currentUser.UserId);
        if (myResolution is null)
        {
            myResolution = new TaskResolution { TaskItemId = task.Id, UserId = currentUser.UserId };
            db.TaskResolutions.Add(myResolution);
            task.Resolutions.Add(myResolution);
        }

        myResolution.IsResolved = request.IsResolved;
        myResolution.Report = request.IsResolved ? request.Report?.Trim() : null;
        myResolution.ResolvedAt = request.IsResolved ? DateTime.UtcNow : null;

        var resolutionAction = request.IsResolved ? "sonuçlandırdı" : "yeniden açtı";
        activityLog.Log(currentUser.UserId, $"\"{task.Title}\" günlük işindeki kendi sorumluluğunu {resolutionAction}.", ActivityCategory.Resolve, task.Id);

        var allResolved = task.Assignees.Count > 0 &&
            task.Assignees.All(a => task.Resolutions.Any(r => r.UserId == a.Id && r.IsResolved));

        if (allResolved && !task.IsResolved)
        {
            task.IsResolved = true;
            task.ResolvedAt = DateTime.UtcNow;
            task.ResolvedByUserId = null;
            task.ResolvedBy = null;
            task.ResultNote = null;
            task.ReopenedAt = null;
            task.ReopenedByUserId = null;
            task.ReopenedBy = null;

            await notificationService.NotifyAdminsAsync(
                $"\"{task.Title}\" günlük işi tüm sorumlular tarafından sonuçlandırıldı.",
                NotificationCategory.Resolve,
                task.Id,
                currentUser.UserId
            );
        }
        else if (!allResolved && task.IsResolved)
        {
            task.IsResolved = false;
            task.ResolvedAt = null;
            task.ResolvedByUserId = null;
            task.ResolvedBy = null;
            task.ResultNote = null;
        }

        await db.SaveChangesAsync();
        return ToResponse(task);
    }

    public async Task<TaskResponse?> ForceResolveAsync(int id, ForceResolveRequest request)
    {
        if (!currentUser.IsAdmin)
        {
            throw new ForbiddenException();
        }

        var task = await db.Tasks
            .Include(t => t.Status)
            .Include(t => t.Assignees)
            .Include(t => t.Requester)
            .Include(t => t.Editors)
            .Include(t => t.EditorGrants).ThenInclude(g => g.User)
            .Include(t => t.ResolvedBy)
            .Include(t => t.ReopenedBy)
            .Include(t => t.Resolutions).ThenInclude(r => r.User)
            .FirstOrDefaultAsync(t => t.Id == id && t.DeletedAt == null);

        if (task is null || !task.IsRoutine)
        {
            return null;
        }

        task.IsResolved = request.IsResolved;
        task.ResultNote = request.IsResolved ? request.Report : null;
        task.ResolvedAt = request.IsResolved ? DateTime.UtcNow : null;
        task.ResolvedByUserId = request.IsResolved ? currentUser.UserId : null;
        task.ResolvedBy = request.IsResolved ? await db.Users.FindAsync(currentUser.UserId) : null;

        if (request.IsResolved)
        {
            task.ReopenedAt = null;
            task.ReopenedByUserId = null;
            task.ReopenedBy = null;
        }
        else
        {
            task.ReopenedAt = DateTime.UtcNow;
            task.ReopenedByUserId = currentUser.UserId;
            task.ReopenedBy = await db.Users.FindAsync(currentUser.UserId);
        }

        var assigneeRecipientIds = task.Assignees.Select(a => a.Id).Where(aid => aid != currentUser.UserId);

        if (request.IsResolved)
        {
            // Bilerek altındaki açık iş akışı kayıtlarına dokunmuyoruz: ana günlük iş
            // "sonuçlandı" durumuna geçer ama sonuçlanmamış kayıtlar detayda olduğu
            // gibi (sonuçlanmamış) görünmeye devam eder.
            await notificationService.NotifyAdminsAsync(
                $"\"{task.Title}\" günlük işi zorla sonuçlandırıldı.",
                NotificationCategory.Resolve,
                task.Id,
                currentUser.UserId
            );
            notificationService.NotifyMany(assigneeRecipientIds, $"\"{task.Title}\" günlük işi zorla sonuçlandırıldı.", NotificationCategory.Resolve, task.Id);
            activityLog.Log(currentUser.UserId, $"\"{task.Title}\" günlük işini zorla sonuçlandırdı.", ActivityCategory.Resolve, task.Id);
        }
        else
        {
            notificationService.NotifyMany(assigneeRecipientIds, $"\"{task.Title}\" günlük işi zorla yeniden açıldı.", NotificationCategory.Resolve, task.Id);
            activityLog.Log(currentUser.UserId, $"\"{task.Title}\" günlük işini zorla yeniden açtı.", ActivityCategory.Resolve, task.Id);
        }

        await db.SaveChangesAsync();
        return ToResponse(task);
    }

    private static string DisplayName(User user)
    {
        var fullName = $"{user.FirstName} {user.LastName}".Trim();
        return string.IsNullOrWhiteSpace(fullName) ? user.Email : fullName;
    }

    private static TaskResponse ToResponse(TaskItem task) => new(
        task.Id,
        task.Title,
        new StatusResponse(task.Status!.Id, task.Status.Name, task.Status.Order, task.Status.Color),
        task.Priority,
        task.StartDate,
        task.EndDate,
        task.Assignees.Select(a => new UserSummary(a.Id, a.Email, a.FirstName, a.LastName, a.Role)).ToList(),
        task.CreatedAt,
        task.CreatedByUserId,
        task.ParentTaskId,
        task.IsRoutine,
        task.Requester is null ? null : new UserSummary(task.Requester.Id, task.Requester.Email, task.Requester.FirstName, task.Requester.LastName, task.Requester.Role),
        task.Description,
        task.DutyDescription,
        task.EditorGrants
            .Where(g => g.User is not null)
            .Select(g => new EditorGrantResponse(new UserSummary(g.User!.Id, g.User.Email, g.User.FirstName, g.User.LastName, g.User.Role), g.Role))
            .ToList(),
        task.IsResolved,
        task.ResultNote,
        task.ResolvedAt,
        task.ResolvedBy is null ? null : new UserSummary(task.ResolvedBy.Id, task.ResolvedBy.Email, task.ResolvedBy.FirstName, task.ResolvedBy.LastName, task.ResolvedBy.Role),
        task.ReopenedAt,
        task.ReopenedBy is null ? null : new UserSummary(task.ReopenedBy.Id, task.ReopenedBy.Email, task.ReopenedBy.FirstName, task.ReopenedBy.LastName, task.ReopenedBy.Role),
        task.Assignees.Select(a =>
        {
            var resolution = task.Resolutions.FirstOrDefault(r => r.UserId == a.Id);
            return new ResolutionEntryResponse(a.Id, DisplayName(a), resolution?.IsResolved ?? false, resolution?.Report, resolution?.ResolvedAt);
        }).ToList(),
        task.IsPrivate
    );
}
