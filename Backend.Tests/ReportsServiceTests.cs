using Backend.Common;
using Backend.Modules.ActivityLog;
using Backend.Modules.Reports;
using Backend.Modules.RoutineWorkLog;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Backend.Tests;

public class ReportsServiceTests
{
    private const int Admin = TasksTestEnv.AdminId, WorkerA = TasksTestEnv.WorkerA, WorkerB = TasksTestEnv.WorkerB,
        Outsider = TasksTestEnv.Outsider;

    private static ReportsService Reports(TasksTestEnv env) =>
        new(env.Context, env.Current, env.Tasks, ModuleSeed.Table(env), ModuleSeed.WorkLogs(env), new ActivityLogService(env.Context));

    // ---------- Generate ----------

    [Fact]
    public async Task Generate_TableTask_SnapshotHoldsTableValuesAndDistinctSortedUsedTags()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env, title: "Proje");
        var table = ModuleSeed.Table(env);
        var column = await table.AddColumnAsync(task.Id, "Durum");
        var row1 = await table.AddRowAsync(task.Id);
        var row2 = await table.AddRowAsync(task.Id);
        await table.SetCellAsync(row1!.Id, column!.Id, "hazir");
        await table.AddCellTagAsync(row1.Id, column.Id, "zeta");
        await table.AddCellTagAsync(row2!.Id, column.Id, "zeta");
        await table.AddCellTagAsync(row2.Id, column.Id, "alfa");

        var report = await Reports(env).GenerateAsync(task.Id);

        Assert.Equal("Proje", report!.TaskTitle);
        Assert.False(report.IsRoutine);
        Assert.Null(report.Content.WorkLogs);
        Assert.Equal(2, report.Content.Table!.Rows.Count);
        Assert.Equal("hazir", report.Content.Table.Rows.Single(r => r.Id == row1.Id).Cells[column.Id].Value);
        Assert.Equal(["@alfa", "@zeta"], report.Content.UsedTags.Select(t => t.Name).ToArray());
        Assert.Equal(1, await env.Context.TaskReports.CountAsync());
    }

    [Fact]
    public async Task Generate_RoutineTask_SnapshotHoldsWorkLogsNotTable()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env, creatorId: WorkerA, isRoutine: true);
        env.As(WorkerA);
        var workLogs = ModuleSeed.WorkLogs(env);
        await workLogs.CreateAsync(task.Id, new CreateWorkLogRequest("Bir"));
        await workLogs.CreateAsync(task.Id, new CreateWorkLogRequest("Iki"));

        var report = await Reports(env).GenerateAsync(task.Id);

        Assert.True(report!.IsRoutine);
        Assert.Null(report.Content.Table);
        Assert.Empty(report.Content.UsedTags);
        Assert.Equal(["Bir", "Iki"], report.Content.WorkLogs!.Select(w => w.Note).OrderByDescending(n => n == "Bir").ToArray());
        Assert.Equal(WorkerA, (await env.Context.TaskReports.SingleAsync()).GeneratedByUserId);
    }

    [Fact]
    public async Task Generate_MissingOrInvisiblePrivateTask_ReturnsNull_AndStoresNothing()
    {
        using var env = new TasksTestEnv();
        var priv = await ModuleSeed.TaskAsync(env, isPrivate: true);
        env.As(Outsider);

        Assert.Null(await Reports(env).GenerateAsync(priv.Id));
        Assert.Null(await Reports(env).GenerateAsync(999));
        Assert.Equal(0, await env.Context.TaskReports.CountAsync());
    }

    [Fact]
    public async Task Generate_SnapshotIsFrozen_LaterTableChangesDoNotAffectStoredReport()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env);
        var table = ModuleSeed.Table(env);
        var column = await table.AddColumnAsync(task.Id, "A");
        var row = await table.AddRowAsync(task.Id);
        await table.SetCellAsync(row!.Id, column!.Id, "ilk");
        var service = Reports(env);
        var generated = await service.GenerateAsync(task.Id);

        await table.SetCellAsync(row.Id, column.Id, "sonra");

        var loaded = await service.GetByIdAsync(generated!.Id);
        Assert.Equal("ilk", loaded!.Content.Table!.Rows.Single().Cells[column.Id].Value);
    }

    // ---------- GetById ----------

    [Fact]
    public async Task GetById_Generator_AdminAndVisibleTaskUsers_Allowed_Unknown_Null()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env, creatorId: WorkerA);
        env.As(WorkerA);
        var report = await Reports(env).GenerateAsync(task.Id);

        foreach (var user in new[] { WorkerA, Admin, Outsider })
        {
            env.As(user);
            Assert.NotNull(await Reports(env).GetByIdAsync(report!.Id));
        }
        Assert.Null(await Reports(env).GetByIdAsync(999));
    }

    [Fact]
    public async Task GetById_PrivateTaskReport_ForbiddenForUnrelatedUser()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env, creatorId: WorkerA, isPrivate: true);
        env.As(WorkerA);
        var report = await Reports(env).GenerateAsync(task.Id);

        env.As(Outsider);
        await Assert.ThrowsAsync<ForbiddenException>(() => Reports(env).GetByIdAsync(report!.Id));
    }

    [Fact]
    public async Task GetById_Generator_StillReadsOwnReport_AfterLosingAccessToPrivateTask()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env, creatorId: Admin, isPrivate: true, assignees: [WorkerB]);
        env.As(WorkerB);
        var report = await Reports(env).GenerateAsync(task.Id);

        var dbTask = await env.Context.Tasks.Include(t => t.Assignees).FirstAsync(t => t.Id == task.Id);
        dbTask.Assignees.Clear();
        await env.Context.SaveChangesAsync();

        Assert.NotNull(await Reports(env).GetByIdAsync(report!.Id));
    }

    // ---------- History ----------

    [Fact]
    public async Task History_Admin_SeesAll_NewestFirst()
    {
        using var env = new TasksTestEnv();
        var t1 = await ModuleSeed.TaskAsync(env, title: "Bir");
        var t2 = await ModuleSeed.TaskAsync(env, title: "Iki", isPrivate: true);
        await Reports(env).GenerateAsync(t1.Id);
        await Task.Delay(5);
        await Reports(env).GenerateAsync(t2.Id);

        env.As(Admin);
        var history = await Reports(env).GetHistoryAsync();

        Assert.Equal(["Iki", "Bir"], history.Select(h => h.TaskTitle).ToArray());
    }

    [Fact]
    public async Task History_NonAdmin_SeesOwnAndPublicTaskReports_NotPrivateOfOthers()
    {
        using var env = new TasksTestEnv();
        var publicTask = await ModuleSeed.TaskAsync(env, title: "Acik");
        var privateTask = await ModuleSeed.TaskAsync(env, title: "Ozel", isPrivate: true);
        var sharedPrivate = await ModuleSeed.TaskAsync(env, title: "OzelPaylasilan", isPrivate: true, assignees: [Outsider]);
        await Reports(env).GenerateAsync(publicTask.Id);
        await Reports(env).GenerateAsync(privateTask.Id);
        await Reports(env).GenerateAsync(sharedPrivate.Id);

        env.As(Outsider);
        var history = await Reports(env).GetHistoryAsync();

        Assert.Equal(["Acik", "OzelPaylasilan"], history.Select(h => h.TaskTitle).OrderBy(n => n).ToArray());
    }

    [Fact]
    public async Task History_GeneratedByName_FallsBackToEmail_WhenNoName()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env);
        var admin = await env.Context.Users.FirstAsync(u => u.Id == Admin);
        admin.FirstName = "";
        admin.LastName = "";
        await env.Context.SaveChangesAsync();
        await Reports(env).GenerateAsync(task.Id);

        var history = await Reports(env).GetHistoryAsync();

        Assert.Equal(admin.Email, Assert.Single(history).GeneratedByName);
    }

    // ---------- Controller mapping ----------

    [Fact]
    public async Task Controller_NullResult_ReturnsNotFound_ElseOk()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env);
        var controller = new ReportsController(Reports(env));

        Assert.IsType<NotFoundResult>((await controller.Generate(999)).Result);
        Assert.IsType<OkObjectResult>((await controller.Generate(task.Id)).Result);
        Assert.IsType<NotFoundResult>((await controller.GetById(999)).Result);
    }
}
