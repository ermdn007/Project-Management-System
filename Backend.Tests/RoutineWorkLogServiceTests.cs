using Backend.Common;
using Backend.Modules.RoutineWorkLog;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Backend.Tests;

public class RoutineWorkLogServiceTests
{
    private const int Admin = TasksTestEnv.AdminId, Tam = TasksTestEnv.TamId, WorkerA = TasksTestEnv.WorkerA,
        WorkerB = TasksTestEnv.WorkerB, Visitor = TasksTestEnv.VisitorId, Outsider = TasksTestEnv.Outsider;

    // Routine task created by WorkerA; WorkerB is an editor.
    private static Task<Backend.Modules.Tasks.TaskItem> Routine(TasksTestEnv env, bool isPrivate = false, int[]? assignees = null) =>
        ModuleSeed.TaskAsync(env, creatorId: WorkerA, isRoutine: true, isPrivate: isPrivate, workEditors: [WorkerB], assignees: assignees);

    // ---------- Create ----------

    [Fact]
    public async Task Create_CreatorEditorAndAdmin_Succeed_CreatorBecomesLogAssignee()
    {
        using var env = new TasksTestEnv();
        var task = await Routine(env);
        var service = ModuleSeed.WorkLogs(env);

        foreach (var user in new[] { WorkerA, WorkerB, Admin })
        {
            env.As(user);
            var log = await service.CreateAsync(task.Id, new CreateWorkLogRequest($"Kayit{user}"));
            Assert.Equal(user, Assert.Single(log!.Assignees).Id);
            Assert.False(log.IsResolved);
        }
    }

    [Fact]
    public async Task Create_VisitorOutsiderAndGlobalTamWithoutGrant_AreForbidden()
    {
        using var env = new TasksTestEnv();
        var task = await Routine(env);
        var service = ModuleSeed.WorkLogs(env);

        foreach (var user in new[] { Visitor, Outsider, Tam })
        {
            env.As(user);
            await Assert.ThrowsAsync<ForbiddenException>(() => service.CreateAsync(task.Id, new CreateWorkLogRequest("x")));
        }
        Assert.Equal(0, await env.Context.RoutineWorkLogs.CountAsync());
    }

    [Fact]
    public async Task Create_MissingTask_ReturnsNull()
    {
        using var env = new TasksTestEnv();

        Assert.Null(await ModuleSeed.WorkLogs(env).CreateAsync(999, new CreateWorkLogRequest("x")));
    }

    [Fact]
    public async Task Create_ExtraAssignees_AddedToLogAndTask_AndNotified()
    {
        using var env = new TasksTestEnv();
        var task = await Routine(env);
        env.As(WorkerA);

        var log = await ModuleSeed.WorkLogs(env).CreateAsync(task.Id, new CreateWorkLogRequest("Kayit", null, [WorkerB, Outsider]));

        Assert.Equal([WorkerA, WorkerB, Outsider], log!.Assignees.Select(a => a.Id).OrderBy(i => i == WorkerA ? 0 : i == WorkerB ? 1 : 2).ToArray());
        var reloaded = await env.Context.Tasks.Include(t => t.Assignees).FirstAsync(t => t.Id == task.Id);
        Assert.Contains(reloaded.Assignees, a => a.Id == Outsider);
        Assert.Contains(env.Context.Notifications, n => n.UserId == Outsider);
    }

    [Fact]
    public async Task Create_OnResolvedTask_ReopensTask()
    {
        using var env = new TasksTestEnv();
        var task = await Routine(env);
        task.IsResolved = true;
        task.ResolvedAt = DateTime.UtcNow;
        task.ResolvedByUserId = Admin;
        await env.Context.SaveChangesAsync();
        env.As(WorkerA);

        await ModuleSeed.WorkLogs(env).CreateAsync(task.Id, new CreateWorkLogRequest("Yeni is"));

        var reloaded = await env.Context.Tasks.AsNoTracking().FirstAsync(t => t.Id == task.Id);
        Assert.False(reloaded.IsResolved);
        Assert.Null(reloaded.ResolvedAt);
        Assert.Null(reloaded.ResolvedByUserId);
    }

    // ---------- Read ----------

    [Fact]
    public async Task GetForTask_PrivateTask_ForbiddenForOutsider_AllowedForAssignee()
    {
        using var env = new TasksTestEnv();
        var task = await Routine(env, isPrivate: true, assignees: [Tam]);
        env.As(WorkerA);
        await ModuleSeed.WorkLogs(env).CreateAsync(task.Id, new CreateWorkLogRequest("Kayit"));
        var service = ModuleSeed.WorkLogs(env);

        env.As(Outsider);
        await Assert.ThrowsAsync<ForbiddenException>(() => service.GetForTaskAsync(task.Id));
        env.As(Tam);
        Assert.Single((await service.GetForTaskAsync(task.Id))!);
    }

    [Fact]
    public async Task GetForTask_PublicTask_VisitorSeesLogs_MissingTaskNull_DeletedLogHidden()
    {
        using var env = new TasksTestEnv();
        var task = await Routine(env);
        var service = ModuleSeed.WorkLogs(env);
        env.As(WorkerA);
        var keep = await service.CreateAsync(task.Id, new CreateWorkLogRequest("Kalan"));
        var gone = await service.CreateAsync(task.Id, new CreateWorkLogRequest("Silinen"));
        await service.DeleteAsync(gone!.Id);

        env.As(Visitor);
        var logs = await service.GetForTaskAsync(task.Id);

        Assert.Equal(keep!.Id, Assert.Single(logs!).Id);
        Assert.Null(await service.GetForTaskAsync(999));
    }

    // ---------- Update / Delete ----------

    [Fact]
    public async Task Update_EditorSucceeds_OutsiderForbidden_UnknownReturnsNull()
    {
        using var env = new TasksTestEnv();
        var task = await Routine(env);
        var service = ModuleSeed.WorkLogs(env);
        env.As(WorkerA);
        var log = await service.CreateAsync(task.Id, new CreateWorkLogRequest("Eski"));

        env.As(Outsider);
        await Assert.ThrowsAsync<ForbiddenException>(() => service.UpdateAsync(log!.Id, new UpdateWorkLogRequest("Yeni", null)));

        env.As(WorkerB);
        var updated = await service.UpdateAsync(log!.Id, new UpdateWorkLogRequest("Yeni", "aciklama"));
        Assert.Equal("Yeni", updated!.Note);
        Assert.Equal("aciklama", updated.Description);
        Assert.Null(await service.UpdateAsync(999, new UpdateWorkLogRequest("x", null)));
    }

    [Fact]
    public async Task Update_ResolvedLog_IsForbidden_EvenForAdmin()
    {
        using var env = new TasksTestEnv();
        var task = await Routine(env);
        var service = ModuleSeed.WorkLogs(env);
        env.As(WorkerA);
        var log = await service.CreateAsync(task.Id, new CreateWorkLogRequest("Kayit"));
        await service.SetMyResolutionAsync(log!.Id, new SetMyLogResolutionRequest(true, "bitti"));

        env.As(Admin);
        await Assert.ThrowsAsync<ForbiddenException>(() => service.UpdateAsync(log.Id, new UpdateWorkLogRequest("Degis", null)));
    }

    [Fact]
    public async Task Delete_SoftDeletes_WithDeletedBy_ForbiddenForOutsider()
    {
        using var env = new TasksTestEnv();
        var task = await Routine(env);
        var service = ModuleSeed.WorkLogs(env);
        env.As(WorkerA);
        var log = await service.CreateAsync(task.Id, new CreateWorkLogRequest("Kayit"));

        env.As(Outsider);
        await Assert.ThrowsAsync<ForbiddenException>(() => service.DeleteAsync(log!.Id));
        Assert.Null((await env.Context.RoutineWorkLogs.AsNoTracking().SingleAsync()).DeletedAt);

        env.As(WorkerB);
        Assert.True(await service.DeleteAsync(log!.Id));
        var row = await env.Context.RoutineWorkLogs.AsNoTracking().SingleAsync();
        Assert.NotNull(row.DeletedAt);
        Assert.Equal(WorkerB, row.DeletedByUserId);
        Assert.False(await service.DeleteAsync(log.Id));
    }

    [Fact]
    public async Task Delete_Visitor_IsForbidden()
    {
        using var env = new TasksTestEnv();
        var task = await Routine(env);
        var service = ModuleSeed.WorkLogs(env);
        env.As(WorkerA);
        var log = await service.CreateAsync(task.Id, new CreateWorkLogRequest("Kayit"));

        env.As(Visitor);
        await Assert.ThrowsAsync<ForbiddenException>(() => service.DeleteAsync(log!.Id));
    }

    // ---------- Per-assignee resolution ----------

    private static async Task<(WorkLogResponse Log, Backend.Modules.Tasks.TaskItem Task)> TwoApproverLogAsync(TasksTestEnv env)
    {
        var task = await Routine(env);
        env.As(WorkerA);
        var log = await ModuleSeed.WorkLogs(env).CreateAsync(task.Id, new CreateWorkLogRequest("Kayit", null, [WorkerB]));
        return (log!, task);
    }

    [Fact]
    public async Task SetMyResolution_NotAnApprover_IsForbidden()
    {
        using var env = new TasksTestEnv();
        var (log, _) = await TwoApproverLogAsync(env);

        env.As(Outsider);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            ModuleSeed.WorkLogs(env).SetMyResolutionAsync(log.Id, new SetMyLogResolutionRequest(true, "rapor")));
    }

    [Fact]
    public async Task SetMyResolution_NonAdminWithoutReport_FailsValidation()
    {
        using var env = new TasksTestEnv();
        var (log, _) = await TwoApproverLogAsync(env);

        env.As(WorkerA);

        await Assert.ThrowsAsync<ValidationException>(() =>
            ModuleSeed.WorkLogs(env).SetMyResolutionAsync(log.Id, new SetMyLogResolutionRequest(true, "  ")));
        Assert.Equal(0, await env.Context.RoutineWorkLogResolutions.CountAsync());
    }

    [Fact]
    public async Task SetMyResolution_OnlyOneOfTwoApprovers_LogStaysOpen_ThenResolvesWhenBothDone()
    {
        using var env = new TasksTestEnv();
        var (log, _) = await TwoApproverLogAsync(env);
        var service = ModuleSeed.WorkLogs(env);

        env.As(WorkerA);
        var afterFirst = await service.SetMyResolutionAsync(log.Id, new SetMyLogResolutionRequest(true, "  A raporu  "));
        Assert.False(afterFirst!.IsResolved);
        Assert.Equal("A raporu", afterFirst.Resolutions.Single(r => r.UserId == WorkerA).Report);

        env.As(WorkerB);
        var afterSecond = await service.SetMyResolutionAsync(log.Id, new SetMyLogResolutionRequest(true, "B raporu"));
        Assert.True(afterSecond!.IsResolved);
        Assert.NotNull(afterSecond.ResolvedAt);
        Assert.All(afterSecond.Resolutions, r => Assert.True(r.IsResolved));
    }

    [Fact]
    public async Task SetMyResolution_AdminApproverCanResolveWithoutReport()
    {
        using var env = new TasksTestEnv();
        var task = await Routine(env);
        env.As(Admin);
        var service = ModuleSeed.WorkLogs(env);
        var log = await service.CreateAsync(task.Id, new CreateWorkLogRequest("Kayit"));

        var result = await service.SetMyResolutionAsync(log!.Id, new SetMyLogResolutionRequest(true));

        Assert.True(result!.IsResolved);
    }

    [Fact]
    public async Task SetMyResolution_Unresolving_ReopensLogAndResolvedTask()
    {
        using var env = new TasksTestEnv();
        var task = await Routine(env);
        env.As(WorkerA);
        var service = ModuleSeed.WorkLogs(env);
        var log = await service.CreateAsync(task.Id, new CreateWorkLogRequest("Kayit"));
        await service.SetMyResolutionAsync(log!.Id, new SetMyLogResolutionRequest(true, "bitti"));

        var dbTask = await env.Context.Tasks.FirstAsync(t => t.Id == task.Id);
        dbTask.IsResolved = true;
        await env.Context.SaveChangesAsync();

        var reopened = await service.SetMyResolutionAsync(log.Id, new SetMyLogResolutionRequest(false));

        Assert.False(reopened!.IsResolved);
        Assert.Null(reopened.ResolvedAt);
        Assert.False((await env.Context.Tasks.AsNoTracking().FirstAsync(t => t.Id == task.Id)).IsResolved);
    }

    [Fact]
    public async Task SetMyResolution_UnknownLog_ReturnsNull()
    {
        using var env = new TasksTestEnv();

        Assert.Null(await ModuleSeed.WorkLogs(env).SetMyResolutionAsync(999, new SetMyLogResolutionRequest(true, "x")));
    }

    // ---------- Force resolve ----------

    [Fact]
    public async Task ForceResolve_NonAdmin_IsForbidden()
    {
        using var env = new TasksTestEnv();
        var (log, _) = await TwoApproverLogAsync(env);

        foreach (var user in new[] { WorkerA, Tam })
        {
            env.As(user);
            await Assert.ThrowsAsync<ForbiddenException>(() =>
                ModuleSeed.WorkLogs(env).ForceResolveAsync(log.Id, new ForceResolveLogRequest(true, "x")));
        }
    }

    [Fact]
    public async Task ForceResolve_AdminResolvesThenReopens_RecordsWho()
    {
        using var env = new TasksTestEnv();
        var (log, _) = await TwoApproverLogAsync(env);
        var service = ModuleSeed.WorkLogs(env);
        env.As(Admin);

        var resolved = await service.ForceResolveAsync(log.Id, new ForceResolveLogRequest(true, "zorla"));
        Assert.True(resolved!.IsResolved);
        Assert.Equal("zorla", resolved.ResultNote);
        Assert.Equal(Admin, resolved.ResolvedByUserId);

        var reopened = await service.ForceResolveAsync(log.Id, new ForceResolveLogRequest(false));
        Assert.False(reopened!.IsResolved);
        Assert.Null(reopened.ResultNote);
        Assert.Equal(Admin, reopened.ReopenedByUserId);
        Assert.NotNull(reopened.ReopenedAt);

        Assert.Null(await service.ForceResolveAsync(999, new ForceResolveLogRequest(true)));
    }
}
