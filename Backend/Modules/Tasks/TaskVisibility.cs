using System.Linq.Expressions;

namespace Backend.Modules.Tasks;

// Single source of truth for "can this user see this task" — reused by every module that
// lists or looks up tasks (TasksService, TagsService, ReportsService, CustomTableService,
// RoutineWorkLogService, TaskGeneralNoteService) so the public/private rule stays consistent
// everywhere instead of being reimplemented (and potentially drifting) per module.
//
// Rule: a non-private task is visible to everyone. A private task (Admin-only to create) is
// visible only to its creator, assignees, and editors — Admin always sees everything.
public static class TaskVisibility
{
    /// For use inside EF Core LINQ queries (translated to SQL) — does not check IsAdmin;
    /// callers should skip applying this filter entirely when currentUser.IsAdmin.
    public static Expression<Func<TaskItem, bool>> VisibleTo(int userId) =>
        t => !t.IsPrivate ||
             t.CreatedByUserId == userId ||
             t.Assignees.Any(a => a.Id == userId) ||
             t.Editors.Any(e => e.Id == userId);

    /// For an already-loaded TaskItem (with Assignees/Editors included) — does not check
    /// IsAdmin; callers should short-circuit true when currentUser.IsAdmin.
    public static bool IsVisibleTo(TaskItem task, int userId) =>
        !task.IsPrivate ||
        task.CreatedByUserId == userId ||
        task.Assignees.Any(a => a.Id == userId) ||
        task.Editors.Any(e => e.Id == userId);
}
