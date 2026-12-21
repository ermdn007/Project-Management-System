using System.Reflection;
using Backend.Common;
using Backend.Modules.ActivityLog;
using Backend.Modules.RoutineWorkLog;
using Backend.Modules.TaskNotes;
using Backend.Modules.Trash;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Backend.Tests;

public class TrashServiceTests
{
    private const int Admin = TasksTestEnv.AdminId, WorkerA = TasksTestEnv.WorkerA, WorkerB = TasksTestEnv.WorkerB,
        Outsider = TasksTestEnv.Outsider;

    private sealed class Fixture : IDisposable
    {
        public TasksTestEnv Env { get; } = new();
        public TempUploads Uploads { get; } = new();
        public TrashService Trash { get; }

        public Fixture() => Trash = new TrashService(Env.Context, Env.Current, Uploads.Storage);

        public TaskNoteService LogNotes => new(Env.Context, Env.Current, Uploads.Storage, new ActivityLogService(Env.Context));
        public TaskGeneralNoteService GeneralNotes => new(Env.Context, Env.Current, Uploads.Storage);

        public void Dispose()
        {
            Env.Dispose();
            Uploads.Dispose();
        }
    }

    private static async Task SoftDeleteAsync(TasksTestEnv env, int taskId, DateTime? at = null)
    {
        var task = await env.Context.Tasks.FirstAsync(t => t.Id == taskId);
        task.DeletedAt = at ?? DateTime.UtcNow;
        task.DeletedByUserId = Admin;
        await env.Context.SaveChangesAsync();
    }

    // ---------- Listing ----------

    [Fact]
    public async Task GetAll_NonAdmin_SeesOnlyTasksTheyCreated_AdminSeesAll()
    {
        using var f = new Fixture();
        var mine = await ModuleSeed.TaskAsync(f.Env, creatorId: WorkerA, title: "Benim");
        var theirs = await ModuleSeed.TaskAsync(f.Env, creatorId: WorkerB, title: "Onun", workEditors: [WorkerA]);
        await SoftDeleteAsync(f.Env, mine.Id);
        await SoftDeleteAsync(f.Env, theirs.Id);

        f.Env.As(WorkerA);
        Assert.Equal("Benim", Assert.Single(await f.Trash.GetAllAsync()).Title);

        f.Env.As(Admin);
        Assert.Equal(2, (await f.Trash.GetAllAsync()).Count);
    }

    [Fact]
    public async Task GetAll_ExpiresAtIs30DaysAfterDeletion_AndLabelsMatchKind()
    {
        using var f = new Fixture();
        var project = await ModuleSeed.TaskAsync(f.Env, title: "Proje");
        var routine = await ModuleSeed.TaskAsync(f.Env, title: "Gunluk", isRoutine: true);
        var deletedAt = new DateTime(2026, 1, 10, 12, 0, 0, DateTimeKind.Utc);
        await SoftDeleteAsync(f.Env, project.Id, deletedAt);
        await SoftDeleteAsync(f.Env, routine.Id, deletedAt);

        var items = await f.Trash.GetAllAsync();

        Assert.All(items, i => Assert.Equal(deletedAt.AddDays(30), i.ExpiresAt));
        Assert.Equal("Proje", items.Single(i => i.Title == "Proje").SubtitleContext);
        Assert.Equal("Günlük görev", items.Single(i => i.Title == "Gunluk").SubtitleContext);
    }

    [Fact]
    public async Task GetAll_ChildOfDeletedParent_IsNotListedSeparately()
    {
        using var f = new Fixture();
        var parent = await ModuleSeed.TaskAsync(f.Env, title: "Ust");
        var child = await ModuleSeed.TaskAsync(f.Env, title: "Alt", parentId: parent.Id);
        var lonelyChild = await ModuleSeed.TaskAsync(f.Env, title: "Tek alt", parentId: (await ModuleSeed.TaskAsync(f.Env, title: "Canli ust")).Id);
        await SoftDeleteAsync(f.Env, parent.Id);
        await SoftDeleteAsync(f.Env, child.Id);
        await SoftDeleteAsync(f.Env, lonelyChild.Id);

        var items = await f.Trash.GetAllAsync();

        Assert.Equal(["Tek alt", "Ust"], items.Select(i => i.Title).OrderBy(t => t).ToArray());
        Assert.Equal("Alt proje", items.Single(i => i.Title == "Tek alt").SubtitleContext);
    }

    [Fact]
    public async Task GetAll_NotDeletedThings_AreNotListed()
    {
        using var f = new Fixture();
        await ModuleSeed.TaskAsync(f.Env);

        Assert.Empty(await f.Trash.GetAllAsync());
    }

    // ---------- Tasks ----------

    [Fact]
    public async Task RestoreTask_RestoresChildrenRecursively()
    {
        using var f = new Fixture();
        var parent = await ModuleSeed.TaskAsync(f.Env, creatorId: WorkerA);
        var child = await ModuleSeed.TaskAsync(f.Env, creatorId: WorkerA, parentId: parent.Id);
        var grandChild = await ModuleSeed.TaskAsync(f.Env, creatorId: WorkerA, parentId: child.Id);
        foreach (var t in new[] { parent, child, grandChild })
        {
            await SoftDeleteAsync(f.Env, t.Id);
        }
        f.Env.As(WorkerA);

        Assert.True(await f.Trash.RestoreTaskAsync(parent.Id));

        var tasks = await f.Env.Context.Tasks.AsNoTracking().ToListAsync();
        Assert.All(tasks, t => { Assert.Null(t.DeletedAt); Assert.Null(t.DeletedByUserId); });
    }

    [Fact]
    public async Task RestoreTask_NonCreatorForbidden_AdminAllowed_NotDeletedReturnsFalse()
    {
        using var f = new Fixture();
        var task = await ModuleSeed.TaskAsync(f.Env, creatorId: WorkerA, workEditors: [WorkerB]);
        await SoftDeleteAsync(f.Env, task.Id);

        f.Env.As(WorkerB);
        await Assert.ThrowsAsync<ForbiddenException>(() => f.Trash.RestoreTaskAsync(task.Id));
        Assert.NotNull((await f.Env.Context.Tasks.AsNoTracking().SingleAsync()).DeletedAt);

        f.Env.As(Admin);
        Assert.True(await f.Trash.RestoreTaskAsync(task.Id));
        Assert.False(await f.Trash.RestoreTaskAsync(task.Id));
        Assert.False(await f.Trash.RestoreTaskAsync(999));
    }

    [Fact]
    public async Task PurgeTask_CreatorRemovesForGood_OthersForbidden_LiveTaskUntouched()
    {
        using var f = new Fixture();
        var deleted = await ModuleSeed.TaskAsync(f.Env, creatorId: WorkerA);
        var live = await ModuleSeed.TaskAsync(f.Env, creatorId: WorkerA);
        await SoftDeleteAsync(f.Env, deleted.Id);

        f.Env.As(Outsider);
        await Assert.ThrowsAsync<ForbiddenException>(() => f.Trash.PurgeTaskAsync(deleted.Id));

        f.Env.As(WorkerA);
        Assert.False(await f.Trash.PurgeTaskAsync(live.Id));
        Assert.True(await f.Trash.PurgeTaskAsync(deleted.Id));
        Assert.Equal(live.Id, (await f.Env.Context.Tasks.AsNoTracking().SingleAsync()).Id);
    }

    // ---------- Work logs ----------

    private static async Task<int> DeletedLogAsync(Fixture f)
    {
        var task = await ModuleSeed.TaskAsync(f.Env, creatorId: WorkerA, isRoutine: true, workEditors: [WorkerB]);
        f.Env.As(WorkerA);
        var log = await ModuleSeed.WorkLogs(f.Env).CreateAsync(task.Id, new CreateWorkLogRequest("Kayit"));
        await ModuleSeed.WorkLogs(f.Env).DeleteAsync(log!.Id);
        return log.Id;
    }

    [Fact]
    public async Task WorkLog_ListedForCreatorAndEditor_NotForOutsider()
    {
        using var f = new Fixture();
        await DeletedLogAsync(f);

        foreach (var user in new[] { WorkerA, WorkerB, Admin })
        {
            f.Env.As(user);
            var item = Assert.Single(await f.Trash.GetAllAsync());
            Assert.Equal(TrashItemType.RoutineWorkLog, item.Type);
        }
        f.Env.As(Outsider);
        Assert.Empty(await f.Trash.GetAllAsync());
    }

    [Fact]
    public async Task WorkLog_RestoreByEditor_BringsItBack_OutsiderForbidden()
    {
        using var f = new Fixture();
        var logId = await DeletedLogAsync(f);

        f.Env.As(Outsider);
        await Assert.ThrowsAsync<ForbiddenException>(() => f.Trash.RestoreWorkLogAsync(logId));

        f.Env.As(WorkerB);
        Assert.True(await f.Trash.RestoreWorkLogAsync(logId));
        var log = await f.Env.Context.RoutineWorkLogs.AsNoTracking().SingleAsync();
        Assert.Null(log.DeletedAt);
        Assert.Null(log.DeletedByUserId);
        Assert.False(await f.Trash.RestoreWorkLogAsync(logId));
    }

    [Fact]
    public async Task WorkLog_Purge_RemovesRow_OutsiderForbidden()
    {
        using var f = new Fixture();
        var logId = await DeletedLogAsync(f);

        f.Env.As(Outsider);
        await Assert.ThrowsAsync<ForbiddenException>(() => f.Trash.PurgeWorkLogAsync(logId));
        Assert.Equal(1, await f.Env.Context.RoutineWorkLogs.CountAsync());

        f.Env.As(WorkerA);
        Assert.True(await f.Trash.PurgeWorkLogAsync(logId));
        Assert.Equal(0, await f.Env.Context.RoutineWorkLogs.CountAsync());
    }

    // ---------- Custom tables ----------

    private static async Task<int> TaskWithDeletedTableAsync(Fixture f)
    {
        var task = await ModuleSeed.TaskAsync(f.Env, creatorId: WorkerA, workEditors: [WorkerB]);
        f.Env.As(WorkerA);
        var table = ModuleSeed.Table(f.Env);
        await table.AddColumnAsync(task.Id, "A");
        await table.AddRowAsync(task.Id);
        await table.DeleteTableAsync(task.Id);
        return task.Id;
    }

    [Fact]
    public async Task Table_DeletedTable_ListedAndRestorable_ByEditor_NotByOutsider()
    {
        using var f = new Fixture();
        var taskId = await TaskWithDeletedTableAsync(f);

        f.Env.As(WorkerB);
        var item = Assert.Single(await f.Trash.GetAllAsync());
        Assert.Equal(TrashItemType.CustomTable, item.Type);

        f.Env.As(Outsider);
        Assert.Empty(await f.Trash.GetAllAsync());
        await Assert.ThrowsAsync<ForbiddenException>(() => f.Trash.RestoreTableAsync(taskId));

        f.Env.As(WorkerB);
        Assert.True(await f.Trash.RestoreTableAsync(taskId));
        var restored = await ModuleSeed.Table(f.Env).GetForTaskAsync(taskId);
        Assert.Single(restored!.Columns);
        Assert.Single(restored.Rows);
        Assert.Empty(await f.Trash.GetAllAsync());
    }

    [Fact]
    public async Task Table_RestoreWithNothingInTrash_ReturnsFalse()
    {
        using var f = new Fixture();
        var task = await ModuleSeed.TaskAsync(f.Env);

        Assert.False(await f.Trash.RestoreTableAsync(task.Id));
        Assert.False(await f.Trash.RestoreTableAsync(999));
        Assert.False(await f.Trash.PurgeTableAsync(task.Id));
    }

    [Fact]
    public async Task Table_Purge_RemovesRowsAndColumns_OutsiderForbidden()
    {
        using var f = new Fixture();
        var taskId = await TaskWithDeletedTableAsync(f);

        f.Env.As(Outsider);
        await Assert.ThrowsAsync<ForbiddenException>(() => f.Trash.PurgeTableAsync(taskId));

        f.Env.As(WorkerA);
        Assert.True(await f.Trash.PurgeTableAsync(taskId));
        Assert.Equal(0, await f.Env.Context.CustomRows.CountAsync());
        Assert.Equal(0, await f.Env.Context.CustomColumns.CountAsync());
    }

    [Fact]
    public async Task Table_OnlyLatestDeletedGenerationIsRestored()
    {
        using var f = new Fixture();
        var taskId = await TaskWithDeletedTableAsync(f);
        var table = ModuleSeed.Table(f.Env);
        await Task.Delay(20);
        await table.AddColumnAsync(taskId, "Yeni");
        await table.AddRowAsync(taskId);
        await table.AddRowAsync(taskId);
        await Task.Delay(20);
        await table.DeleteTableAsync(taskId);

        Assert.Single(await f.Trash.GetAllAsync());
        Assert.True(await f.Trash.RestoreTableAsync(taskId));

        var restored = await table.GetForTaskAsync(taskId);
        Assert.Equal(["Yeni"], restored!.Columns.Select(c => c.Name).ToArray());
        Assert.Equal(2, restored.Rows.Count);
        Assert.Equal(1, await f.Env.Context.CustomRows.CountAsync(r => r.DeletedAt != null));
    }

    [Fact]
    public async Task SubTable_DeletedSubTable_ListedAndRestorable()
    {
        using var f = new Fixture();
        var task = await ModuleSeed.TaskAsync(f.Env, creatorId: WorkerA);
        f.Env.As(WorkerA);
        var table = ModuleSeed.Table(f.Env);
        var row = await table.AddRowAsync(task.Id);
        await table.CreateSubTableAsync(row!.Id);
        await table.DeleteSubTableAsync(row.Id);

        var item = Assert.Single(await f.Trash.GetAllAsync());
        Assert.Equal(TrashItemType.CustomSubTable, item.Type);
        Assert.Equal(row.Id, item.Id);

        f.Env.As(Outsider);
        await Assert.ThrowsAsync<ForbiddenException>(() => f.Trash.RestoreSubTableAsync(row.Id));

        f.Env.As(WorkerA);
        Assert.True(await f.Trash.RestoreSubTableAsync(row.Id));
        Assert.NotEmpty((await table.GetSubTableAsync(row.Id))!.Columns);
    }

    // ---------- Notes ----------

    [Fact]
    public async Task GeneralNote_RestoreAndPurge_Permissions_AndPurgeDeletesAttachmentFile()
    {
        using var f = new Fixture();
        var task = await ModuleSeed.TaskAsync(f.Env, creatorId: WorkerA, workEditors: [WorkerB]);
        f.Env.As(WorkerA);
        var note = await f.GeneralNotes.CreateAsync(task.Id, new CreateTaskNoteRequest("not"));
        await f.GeneralNotes.UploadAttachmentsAsync(note!.Id, TempUploads.Files(TempUploads.File()));
        await f.GeneralNotes.DeleteAsync(note.Id);
        Assert.Equal(1, f.Uploads.FileCount);

        Assert.Equal(TrashItemType.TaskGeneralNote, Assert.Single(await f.Trash.GetAllAsync()).Type);

        f.Env.As(Outsider);
        await Assert.ThrowsAsync<ForbiddenException>(() => f.Trash.RestoreGeneralNoteAsync(note.Id));
        await Assert.ThrowsAsync<ForbiddenException>(() => f.Trash.PurgeGeneralNoteAsync(note.Id));

        f.Env.As(WorkerB);
        Assert.True(await f.Trash.RestoreGeneralNoteAsync(note.Id));
        Assert.Null((await f.Env.Context.TaskGeneralNotes.AsNoTracking().SingleAsync()).DeletedAt);

        f.Env.As(WorkerA);
        await f.GeneralNotes.DeleteAsync(note.Id);
        Assert.True(await f.Trash.PurgeGeneralNoteAsync(note.Id));
        Assert.Equal(0, await f.Env.Context.TaskGeneralNotes.CountAsync());
        Assert.Equal(0, f.Uploads.FileCount);
    }

    [Fact]
    public async Task LogNote_RestoreAndPurge_Permissions_AndPurgeDeletesAttachmentFile()
    {
        using var f = new Fixture();
        var task = await ModuleSeed.TaskAsync(f.Env, creatorId: WorkerA, isRoutine: true, workEditors: [WorkerB]);
        f.Env.As(WorkerA);
        var log = await ModuleSeed.WorkLogs(f.Env).CreateAsync(task.Id, new CreateWorkLogRequest("Kayit"));
        var note = await f.LogNotes.CreateAsync(log!.Id, new CreateTaskNoteRequest("not"));
        await f.LogNotes.UploadAttachmentsAsync(note!.Id, TempUploads.Files(TempUploads.File()));
        await f.LogNotes.DeleteAsync(note.Id);

        Assert.Equal(TrashItemType.TaskNote, Assert.Single(await f.Trash.GetAllAsync()).Type);

        f.Env.As(Outsider);
        await Assert.ThrowsAsync<ForbiddenException>(() => f.Trash.RestoreLogNoteAsync(note.Id));
        await Assert.ThrowsAsync<ForbiddenException>(() => f.Trash.PurgeLogNoteAsync(note.Id));

        f.Env.As(WorkerB);
        Assert.True(await f.Trash.RestoreLogNoteAsync(note.Id));
        Assert.Null((await f.Env.Context.TaskNotes.AsNoTracking().SingleAsync()).DeletedAt);

        f.Env.As(WorkerA);
        await f.LogNotes.DeleteAsync(note.Id);
        Assert.True(await f.Trash.PurgeLogNoteAsync(note.Id));
        Assert.Equal(0, await f.Env.Context.TaskNotes.CountAsync());
        Assert.Equal(0, f.Uploads.FileCount);
    }

    // ---------- Empty trash ----------

    [Fact]
    public async Task EmptyTrash_NonAdmin_PurgesOnlyWhatTheyCanSee()
    {
        using var f = new Fixture();
        var mine = await ModuleSeed.TaskAsync(f.Env, creatorId: WorkerA);
        var theirs = await ModuleSeed.TaskAsync(f.Env, creatorId: WorkerB);
        await SoftDeleteAsync(f.Env, mine.Id);
        await SoftDeleteAsync(f.Env, theirs.Id);

        f.Env.As(WorkerA);
        await f.Trash.EmptyTrashAsync();

        Assert.Equal(theirs.Id, (await f.Env.Context.Tasks.AsNoTracking().SingleAsync()).Id);
    }

    [Fact]
    public async Task EmptyTrash_Admin_PurgesEverythingIncludingNotesAndTables()
    {
        using var f = new Fixture();
        var deletedTask = await ModuleSeed.TaskAsync(f.Env, creatorId: WorkerA);
        await SoftDeleteAsync(f.Env, deletedTask.Id);
        await TaskWithDeletedTableAsync(f);
        await DeletedLogAsync(f);
        f.Env.As(Admin);

        await f.Trash.EmptyTrashAsync();

        Assert.Empty(await f.Trash.GetAllAsync());
        Assert.Equal(0, await f.Env.Context.CustomRows.CountAsync());
        Assert.Equal(0, await f.Env.Context.RoutineWorkLogs.CountAsync());
        Assert.False(await f.Env.Context.Tasks.AnyAsync(t => t.Id == deletedTask.Id));
    }

    // ---------- Controller mapping ----------

    [Fact]
    public async Task Controller_RestoreUnknown_NotFound_RestoreKnown_NoContent()
    {
        using var f = new Fixture();
        var task = await ModuleSeed.TaskAsync(f.Env);
        await SoftDeleteAsync(f.Env, task.Id);
        var controller = new TrashController(f.Trash);

        Assert.IsType<NotFoundResult>(await controller.RestoreTask(999));
        Assert.IsType<NoContentResult>(await controller.RestoreTask(task.Id));
    }

    // ---------- Background cleanup (30-day retention) ----------

    [Fact]
    public async Task CleanupService_PurgesOnlyItemsOlderThan30Days()
    {
        using var f = new Fixture();
        var old = await ModuleSeed.TaskAsync(f.Env, title: "Eski");
        var recent = await ModuleSeed.TaskAsync(f.Env, title: "Yakin");
        var live = await ModuleSeed.TaskAsync(f.Env, title: "Canli");
        await SoftDeleteAsync(f.Env, old.Id, DateTime.UtcNow.AddDays(-31));
        await SoftDeleteAsync(f.Env, recent.Id, DateTime.UtcNow.AddDays(-29));

        // AppDbContext registered as a singleton instance so disposing the scope does not dispose the test's context.
        var services = new ServiceCollection().AddSingleton(f.Env.Context).BuildServiceProvider();
        var cleanup = new TrashCleanupService(services.GetRequiredService<IServiceScopeFactory>());
        var purge = typeof(TrashCleanupService).GetMethod("PurgeExpiredAsync", BindingFlags.NonPublic | BindingFlags.Instance)!;

        await (Task)purge.Invoke(cleanup, [CancellationToken.None])!;

        var titles = await f.Env.Context.Tasks.AsNoTracking().Select(t => t.Title).OrderBy(t => t).ToListAsync();
        Assert.Equal(["Canli", "Yakin"], titles);
    }
}
