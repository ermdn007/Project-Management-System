using Backend.Data;
using Backend.Modules.Auth;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.Tags;

public class TagsService(AppDbContext db, ICurrentUserService currentUser)
{
    public async Task<List<TagDto>> GetAllAsync()
    {
        return await db.Tags
            .OrderBy(t => t.Name)
            .Select(t => new TagDto(t.Id, t.Name, t.Color))
            .ToListAsync();
    }

    public async Task<List<TagReportItem>> GetReportAsync()
    {
        var taskQuery = db.Tasks.Where(t => t.DeletedAt == null).AsQueryable();
        if (!currentUser.IsAdmin)
        {
            taskQuery = taskQuery.Where(t =>
                t.CreatedByUserId == currentUser.UserId ||
                t.Assignees.Any(a => a.Id == currentUser.UserId) ||
                t.Editors.Any(e => e.Id == currentUser.UserId));
        }

        var visibleTasks = await taskQuery.Select(t => new { t.Id, t.Title }).ToListAsync();
        var visibleTaskIds = visibleTasks.Select(t => t.Id).ToHashSet();
        var taskTitlesById = visibleTasks.ToDictionary(t => t.Id, t => t.Title);

        var allTags = await db.Tags.OrderBy(t => t.Name).ToListAsync();

        var taggedCells = await db.CustomCells
            .Include(c => c.Tags)
            .Include(c => c.Row)
            .Where(c => c.Row != null && c.Row.DeletedAt == null && c.Tags.Any())
            .ToListAsync();

        var visibleCells = taggedCells.Where(c => visibleTaskIds.Contains(c.Row!.TaskItemId)).ToList();

        return allTags
            .Select(tag =>
            {
                var matches = visibleCells.Where(c => c.Tags.Any(t => t.Id == tag.Id)).ToList();
                var byTask = matches
                    .GroupBy(c => c.Row!.TaskItemId)
                    .Select(g => new TagReportTaskBreakdown(g.Key, taskTitlesById.GetValueOrDefault(g.Key, "?"), g.Count()))
                    .OrderByDescending(b => b.Count)
                    .ToList();

                return new TagReportItem(tag.Id, tag.Name, tag.Color, matches.Count, byTask);
            })
            .OrderByDescending(r => r.TotalCount)
            .ToList();
    }
}
