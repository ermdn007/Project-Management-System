using Backend.Common;
using Backend.Data;
using Backend.Modules.Auth;
using Backend.Modules.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.ActivityLog;

[ApiController]
[Authorize]
[Route("api/activity-log")]
public class ActivityLogController(AppDbContext db, ICurrentUserService currentUser, TasksService tasksService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ActivityLogPageResponse>> Get(
        [FromQuery] int? userId,
        [FromQuery] int? taskId,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] string? search,
        [FromQuery] int skip = 0,
        [FromQuery] int take = 50)
    {
        // With a taskId, visibility is scoped to that one project — anyone who can already
        // see the task (admin/creator/assignee/editor, per TasksService) can see its logbook.
        // Without one, this is the cross-project admin feed and stays Admin-only.
        if (taskId is int tid)
        {
            if (await tasksService.GetByIdAsync(tid) is null)
            {
                return NotFound();
            }
        }
        else if (!currentUser.IsAdmin)
        {
            throw new ForbiddenException();
        }

        take = Math.Clamp(take, 1, 200);
        skip = Math.Max(skip, 0);

        var query = db.ActivityLogs.AsQueryable();

        if (userId is int uid)
        {
            query = query.Where(a => a.UserId == uid);
        }

        if (taskId is int taskFilter)
        {
            query = query.Where(a => a.TaskItemId == taskFilter);
        }

        if (from is DateOnly fromDate)
        {
            var fromUtc = DateTime.SpecifyKind(fromDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
            query = query.Where(a => a.CreatedAt >= fromUtc);
        }

        if (to is DateOnly toDate)
        {
            var toUtcExclusive = DateTime.SpecifyKind(toDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc).AddDays(1);
            query = query.Where(a => a.CreatedAt < toUtcExclusive);
        }

        // The message text already embeds the task title, note content, and any table
        // values involved (they're quoted inline when the entry is logged), so a plain
        // substring match here doubles as a search over all of those at once.
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(a => a.Message.Contains(term));
        }

        var totalCount = await query.CountAsync();

        var entries = await query
            .Include(a => a.User)
            .Include(a => a.TaskItem)
            .OrderByDescending(a => a.CreatedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync();

        var items = entries.Select(a => new ActivityLogEntryResponse(
            a.Id,
            a.Message,
            a.Category,
            a.TaskItemId,
            a.TaskItem?.Title,
            a.UserId,
            DisplayName(a.User),
            a.CreatedAt
        )).ToList();

        return Ok(new ActivityLogPageResponse(items, totalCount));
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
