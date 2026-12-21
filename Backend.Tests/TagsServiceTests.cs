using Backend.Modules.Tags;
using Xunit;

namespace Backend.Tests;

public class TagsServiceTests
{
    // Puts one tag on one cell of a fresh row of the task's table (admin acts, so no permission noise).
    private static async Task TagCellAsync(TasksTestEnv env, int taskId, string tag)
    {
        var previous = env.Current.UserId;
        env.As(TasksTestEnv.AdminId);
        var table = ModuleSeed.Table(env);
        var column = await table.AddColumnAsync(taskId, "Sutun");
        var row = await table.AddRowAsync(taskId);
        await table.AddCellTagAsync(row!.Id, column!.Id, tag);
        env.As(previous);
    }

    [Fact]
    public async Task GetAll_ReturnsAllTags_SortedByName()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env);
        await TagCellAsync(env, task.Id, "zeta");
        await TagCellAsync(env, task.Id, "alfa");

        var tags = await new TagsService(env.Context, env.Current).GetAllAsync();

        Assert.Equal(["@alfa", "@zeta"], tags.Select(t => t.Name).ToArray());
    }

    [Fact]
    public async Task GetAll_NoTags_ReturnsEmpty()
    {
        using var env = new TasksTestEnv();

        Assert.Empty(await new TagsService(env.Context, env.Current).GetAllAsync());
    }

    [Fact]
    public async Task Report_CountsPerTag_WithPerTaskBreakdown_OrderedByTotalDesc()
    {
        using var env = new TasksTestEnv();
        var t1 = await ModuleSeed.TaskAsync(env, title: "Birinci");
        var t2 = await ModuleSeed.TaskAsync(env, title: "Ikinci");
        await TagCellAsync(env, t1.Id, "acil");
        await TagCellAsync(env, t1.Id, "acil");
        await TagCellAsync(env, t2.Id, "acil");
        await TagCellAsync(env, t2.Id, "normal");

        var report = await new TagsService(env.Context, env.Current).GetReportAsync();

        Assert.Equal(["@acil", "@normal"], report.Select(r => r.TagName).ToArray());
        var acil = report[0];
        Assert.Equal(3, acil.TotalCount);
        Assert.Equal(2, acil.ByTask.Count);
        Assert.Equal(("Birinci", 2), (acil.ByTask[0].TaskTitle, acil.ByTask[0].Count));
        Assert.Equal(("Ikinci", 1), (acil.ByTask[1].TaskTitle, acil.ByTask[1].Count));
        Assert.Equal(1, report[1].TotalCount);
    }

    [Fact]
    public async Task Report_UnusedTag_AppearsWithZeroCount()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env);
        await TagCellAsync(env, task.Id, "kullanilan");
        env.Context.Tags.Add(new Tag { Name = "@kullanilmayan", CreatedByUserId = TasksTestEnv.AdminId });
        await env.Context.SaveChangesAsync();

        var report = await new TagsService(env.Context, env.Current).GetReportAsync();

        var unused = Assert.Single(report, r => r.TagName == "@kullanilmayan");
        Assert.Equal(0, unused.TotalCount);
        Assert.Empty(unused.ByTask);
    }

    [Fact]
    public async Task Report_PrivateTask_HiddenFromUnrelatedUser_VisibleToAssigneeAndAdmin()
    {
        using var env = new TasksTestEnv();
        var priv = await ModuleSeed.TaskAsync(env, title: "Ozel", isPrivate: true, assignees: [TasksTestEnv.WorkerA]);
        var open = await ModuleSeed.TaskAsync(env, title: "Acik");
        await TagCellAsync(env, priv.Id, "gizli");
        await TagCellAsync(env, open.Id, "gizli");
        var service = new TagsService(env.Context, env.Current);

        env.As(TasksTestEnv.Outsider);
        var outsider = Assert.Single(await service.GetReportAsync());
        Assert.Equal(1, outsider.TotalCount);
        Assert.Equal("Acik", Assert.Single(outsider.ByTask).TaskTitle);

        env.As(TasksTestEnv.WorkerA);
        Assert.Equal(2, Assert.Single(await service.GetReportAsync()).TotalCount);

        env.As(TasksTestEnv.AdminId);
        Assert.Equal(2, Assert.Single(await service.GetReportAsync()).TotalCount);
    }

    [Fact]
    public async Task Report_IgnoresSoftDeletedTasksAndRows()
    {
        using var env = new TasksTestEnv();
        var deletedTask = await ModuleSeed.TaskAsync(env, title: "Silinmis");
        var liveTask = await ModuleSeed.TaskAsync(env, title: "Canli");
        await TagCellAsync(env, deletedTask.Id, "etiket");
        await TagCellAsync(env, liveTask.Id, "etiket");
        await TagCellAsync(env, liveTask.Id, "etiket");
        await ModuleSeed.SoftDeleteTaskAsync(env, deletedTask.Id, TasksTestEnv.AdminId);

        // Soft-delete one row of the live task.
        var row = env.Context.CustomRows.First(r => r.TaskItemId == liveTask.Id);
        row.DeletedAt = DateTime.UtcNow;
        await env.Context.SaveChangesAsync();

        var report = await new TagsService(env.Context, env.Current).GetReportAsync();

        var item = Assert.Single(report);
        Assert.Equal(1, item.TotalCount);
        Assert.Equal("Canli", Assert.Single(item.ByTask).TaskTitle);
    }
}
