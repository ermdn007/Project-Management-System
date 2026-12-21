using Backend.Common;
using Backend.Modules.ActivityLog;
using Backend.Modules.RoutineWorkLog;
using Backend.Modules.TaskNotes;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Backend.Tests;

// Covers both note services of the TaskNotes module: TaskNoteService (notes on a routine
// work log) and TaskGeneralNoteService (notes on a task). Controllers are thin and not covered.
public class TaskNoteServiceTests
{
    private const int Admin = TasksTestEnv.AdminId, WorkerA = TasksTestEnv.WorkerA, WorkerB = TasksTestEnv.WorkerB,
        Visitor = TasksTestEnv.VisitorId, Outsider = TasksTestEnv.Outsider;

    private sealed class Fixture : IDisposable
    {
        public TasksTestEnv Env { get; } = new();
        public TempUploads Uploads { get; } = new();
        public TaskNoteService LogNotes { get; }
        public TaskGeneralNoteService GeneralNotes { get; }
        public int TaskId { get; private set; }
        public int LogId { get; private set; }

        public Fixture()
        {
            LogNotes = new TaskNoteService(Env.Context, Env.Current, Uploads.Storage, new ActivityLogService(Env.Context));
            GeneralNotes = new TaskGeneralNoteService(Env.Context, Env.Current, Uploads.Storage);
        }

        // Routine task created by WorkerA with a work log, WorkerB is an editor. Task is public unless asked.
        public async Task<Fixture> InitAsync(bool isPrivate = false)
        {
            var task = await ModuleSeed.TaskAsync(Env, creatorId: WorkerA, isRoutine: true, isPrivate: isPrivate, workEditors: [WorkerB]);
            TaskId = task.Id;
            Env.As(WorkerA);
            LogId = (await ModuleSeed.WorkLogs(Env).CreateAsync(task.Id, new CreateWorkLogRequest("Kayit")))!.Id;
            return this;
        }

        public void Dispose()
        {
            Env.Dispose();
            Uploads.Dispose();
        }
    }

    // ================= Log notes (TaskNoteService) =================

    [Fact]
    public async Task LogNote_Create_CreatorEditorAdmin_Succeed_ContentTrimmed()
    {
        using var f = await new Fixture().InitAsync();

        foreach (var user in new[] { WorkerA, WorkerB, Admin })
        {
            f.Env.As(user);
            var note = await f.LogNotes.CreateAsync(f.LogId, new CreateTaskNoteRequest("  not  "));
            Assert.Equal("not", note!.Content);
            Assert.Equal(user, note.CreatedByUserId);
        }
    }

    [Fact]
    public async Task LogNote_Create_OutsiderForbidden_BlankFailsValidation_UnknownLogNull()
    {
        using var f = await new Fixture().InitAsync();

        f.Env.As(Outsider);
        await Assert.ThrowsAsync<ForbiddenException>(() => f.LogNotes.CreateAsync(f.LogId, new CreateTaskNoteRequest("x")));
        f.Env.As(WorkerA);
        await Assert.ThrowsAsync<ValidationException>(() => f.LogNotes.CreateAsync(f.LogId, new CreateTaskNoteRequest("   ")));
        Assert.Null(await f.LogNotes.CreateAsync(999, new CreateTaskNoteRequest("x")));
        Assert.Equal(0, await f.Env.Context.TaskNotes.CountAsync());
    }

    [Fact]
    public async Task LogNote_GetForLog_OutsiderForbidden_DeletedNoteHidden()
    {
        using var f = await new Fixture().InitAsync();
        var keep = await f.LogNotes.CreateAsync(f.LogId, new CreateTaskNoteRequest("kalan"));
        var gone = await f.LogNotes.CreateAsync(f.LogId, new CreateTaskNoteRequest("silinen"));
        await f.LogNotes.DeleteAsync(gone!.Id);

        var notes = await f.LogNotes.GetForLogAsync(f.LogId);
        Assert.Equal(keep!.Id, Assert.Single(notes!).Id);

        f.Env.As(Outsider);
        await Assert.ThrowsAsync<ForbiddenException>(() => f.LogNotes.GetForLogAsync(f.LogId));
    }

    [Fact]
    public async Task LogNote_Update_OnlyAuthorOrAdmin()
    {
        using var f = await new Fixture().InitAsync();
        var note = await f.LogNotes.CreateAsync(f.LogId, new CreateTaskNoteRequest("eski"));

        f.Env.As(WorkerB);
        await Assert.ThrowsAsync<ForbiddenException>(() => f.LogNotes.UpdateAsync(note!.Id, new UpdateTaskNoteRequest("yeni")));

        f.Env.As(WorkerA);
        var byAuthor = await f.LogNotes.UpdateAsync(note!.Id, new UpdateTaskNoteRequest(" yeni "));
        Assert.Equal("yeni", byAuthor!.Content);
        Assert.NotNull(byAuthor.UpdatedAt);

        f.Env.As(Admin);
        Assert.Equal("admin", (await f.LogNotes.UpdateAsync(note.Id, new UpdateTaskNoteRequest("admin")))!.Content);
        Assert.Null(await f.LogNotes.UpdateAsync(999, new UpdateTaskNoteRequest("x")));
    }

    [Fact]
    public async Task LogNote_Update_BlankFailsValidation()
    {
        using var f = await new Fixture().InitAsync();
        var note = await f.LogNotes.CreateAsync(f.LogId, new CreateTaskNoteRequest("eski"));

        await Assert.ThrowsAsync<ValidationException>(() => f.LogNotes.UpdateAsync(note!.Id, new UpdateTaskNoteRequest(" ")));
    }

    [Fact]
    public async Task LogNote_Update_ResolvedLog_LocksAuthor_ButAdminMayEdit()
    {
        using var f = await new Fixture().InitAsync();
        var note = await f.LogNotes.CreateAsync(f.LogId, new CreateTaskNoteRequest("eski"));
        await ModuleSeed.WorkLogs(f.Env).SetMyResolutionAsync(f.LogId, new SetMyLogResolutionRequest(true, "bitti"));

        await Assert.ThrowsAsync<ForbiddenException>(() => f.LogNotes.UpdateAsync(note!.Id, new UpdateTaskNoteRequest("yeni")));

        f.Env.As(Admin);
        Assert.Equal("yeni", (await f.LogNotes.UpdateAsync(note!.Id, new UpdateTaskNoteRequest("yeni")))!.Content);
    }

    [Fact]
    public async Task LogNote_Delete_SoftDeletes_OnlyAuthorOrAdmin()
    {
        using var f = await new Fixture().InitAsync();
        var note = await f.LogNotes.CreateAsync(f.LogId, new CreateTaskNoteRequest("not"));

        f.Env.As(WorkerB);
        await Assert.ThrowsAsync<ForbiddenException>(() => f.LogNotes.DeleteAsync(note!.Id));
        Assert.Null((await f.Env.Context.TaskNotes.AsNoTracking().SingleAsync()).DeletedAt);

        f.Env.As(Admin);
        Assert.True(await f.LogNotes.DeleteAsync(note!.Id));
        var row = await f.Env.Context.TaskNotes.AsNoTracking().SingleAsync();
        Assert.NotNull(row.DeletedAt);
        Assert.Equal(Admin, row.DeletedByUserId);
        Assert.False(await f.LogNotes.DeleteAsync(note.Id));
    }

    [Fact]
    public async Task LogNote_UploadAttachment_AuthorOnly_StoresFileInTempFolder()
    {
        using var f = await new Fixture().InitAsync();
        var note = await f.LogNotes.CreateAsync(f.LogId, new CreateTaskNoteRequest("not"));

        f.Env.As(Admin);
        await Assert.ThrowsAsync<ForbiddenException>(() => f.LogNotes.UploadAttachmentsAsync(note!.Id, TempUploads.Files(TempUploads.File())));
        Assert.Equal(0, f.Uploads.FileCount);

        f.Env.As(WorkerA);
        var created = await f.LogNotes.UploadAttachmentsAsync(note!.Id, TempUploads.Files(TempUploads.File("a.txt", 5), TempUploads.File("b.pdf", 7)));

        Assert.Equal(2, created!.Count);
        Assert.Equal(["a.txt", "b.pdf"], created.Select(a => a.FileName).ToArray());
        Assert.Equal([5L, 7L], created.Select(a => a.SizeBytes).ToArray());
        Assert.Equal(2, f.Uploads.FileCount);
        Assert.Null(await f.LogNotes.UploadAttachmentsAsync(999, TempUploads.Files(TempUploads.File())));
    }

    [Fact]
    public async Task LogNote_UploadAttachment_NoFilesEmptyFileOrOversize_FailValidation()
    {
        using var f = await new Fixture().InitAsync();
        var note = await f.LogNotes.CreateAsync(f.LogId, new CreateTaskNoteRequest("not"));

        await Assert.ThrowsAsync<ValidationException>(() => f.LogNotes.UploadAttachmentsAsync(note!.Id, TempUploads.Files()));
        await Assert.ThrowsAsync<ValidationException>(() => f.LogNotes.UploadAttachmentsAsync(note!.Id, TempUploads.Files(TempUploads.File("e.txt", 0))));
        await Assert.ThrowsAsync<ValidationException>(() =>
            f.LogNotes.UploadAttachmentsAsync(note!.Id, TempUploads.Files(TempUploads.FakeLength("big.bin", 21L * 1024 * 1024))));
        Assert.Equal(0, f.Uploads.FileCount);
        Assert.Equal(0, await f.Env.Context.TaskNoteAttachments.CountAsync());
    }

    [Fact]
    public async Task LogNote_DeleteAttachment_RemovesRowAndFile_OnlyAuthorOrAdmin()
    {
        using var f = await new Fixture().InitAsync();
        var note = await f.LogNotes.CreateAsync(f.LogId, new CreateTaskNoteRequest("not"));
        var attachment = (await f.LogNotes.UploadAttachmentsAsync(note!.Id, TempUploads.Files(TempUploads.File())))!.Single();

        f.Env.As(WorkerB);
        await Assert.ThrowsAsync<ForbiddenException>(() => f.LogNotes.DeleteAttachmentAsync(attachment.Id));
        Assert.Equal(1, f.Uploads.FileCount);

        f.Env.As(Admin);
        Assert.True(await f.LogNotes.DeleteAttachmentAsync(attachment.Id));
        Assert.Equal(0, f.Uploads.FileCount);
        Assert.Equal(0, await f.Env.Context.TaskNoteAttachments.CountAsync());
        Assert.False(await f.LogNotes.DeleteAttachmentAsync(attachment.Id));
    }

    [Fact]
    public async Task LogNote_Download_AllowedForEditor_ForbiddenForOutsider_NullWhenNoteDeleted()
    {
        using var f = await new Fixture().InitAsync();
        var note = await f.LogNotes.CreateAsync(f.LogId, new CreateTaskNoteRequest("not"));
        var attachment = (await f.LogNotes.UploadAttachmentsAsync(note!.Id, TempUploads.Files(TempUploads.File("rapor.txt"))))!.Single();

        f.Env.As(WorkerB);
        var download = await f.LogNotes.GetAttachmentForDownloadAsync(attachment.Id);
        Assert.Equal("rapor.txt", download!.Value.FileName);
        Assert.StartsWith(f.Uploads.UploadsDir, download.Value.PhysicalPath);
        Assert.True(File.Exists(download.Value.PhysicalPath));

        f.Env.As(Outsider);
        await Assert.ThrowsAsync<ForbiddenException>(() => f.LogNotes.GetAttachmentForDownloadAsync(attachment.Id));

        f.Env.As(WorkerA);
        await f.LogNotes.DeleteAsync(note.Id);
        Assert.Null(await f.LogNotes.GetAttachmentForDownloadAsync(attachment.Id));
    }

    // ================= General task notes (TaskGeneralNoteService) =================

    [Fact]
    public async Task GeneralNote_Create_PublicTask_AnyoneCanSee_ContentTrimmed_BlankFails()
    {
        using var f = await new Fixture().InitAsync();
        f.Env.As(Outsider);

        var note = await f.GeneralNotes.CreateAsync(f.TaskId, new CreateTaskNoteRequest("  genel  "));

        Assert.Equal("genel", note!.Content);
        await Assert.ThrowsAsync<ValidationException>(() => f.GeneralNotes.CreateAsync(f.TaskId, new CreateTaskNoteRequest(" ")));
        Assert.Null(await f.GeneralNotes.CreateAsync(999, new CreateTaskNoteRequest("x")));
    }

    // B-10 (docs/guvenlik/BULGULAR.md): Ziyaretçi "sadece görüntüler" rolü; tablo ve günlük iş servisleri
    // bunu uyguluyordu ama genel not oluşturma uygulamıyordu (arayüzde gizlemek yetmez, sunucu denetler).
    [Fact]
    public async Task GeneralNote_Create_Visitor_Forbidden_EvenOnPublicTask()
    {
        using var f = await new Fixture().InitAsync();
        f.Env.As(Visitor);

        await Assert.ThrowsAsync<ForbiddenException>(() => f.GeneralNotes.CreateAsync(f.TaskId, new CreateTaskNoteRequest("izinsiz")));

        f.Env.As(Admin);
        Assert.Empty((await f.GeneralNotes.GetForTaskAsync(f.TaskId))!);
    }

    [Fact]
    public async Task GeneralNote_PrivateTask_OutsiderForbidden_AssigneeCreatorAdminAllowed()
    {
        using var f = await new Fixture().InitAsync(isPrivate: true);

        f.Env.As(Outsider);
        await Assert.ThrowsAsync<ForbiddenException>(() => f.GeneralNotes.GetForTaskAsync(f.TaskId));
        await Assert.ThrowsAsync<ForbiddenException>(() => f.GeneralNotes.CreateAsync(f.TaskId, new CreateTaskNoteRequest("x")));

        foreach (var user in new[] { WorkerA, WorkerB, Admin })
        {
            f.Env.As(user);
            Assert.NotNull(await f.GeneralNotes.CreateAsync(f.TaskId, new CreateTaskNoteRequest($"n{user}")));
        }
        Assert.Equal(3, (await f.GeneralNotes.GetForTaskAsync(f.TaskId))!.Count);
    }

    [Fact]
    public async Task GeneralNote_DeletedTask_ReturnsNull()
    {
        using var f = await new Fixture().InitAsync();
        await ModuleSeed.SoftDeleteTaskAsync(f.Env, f.TaskId, Admin);

        Assert.Null(await f.GeneralNotes.GetForTaskAsync(f.TaskId));
        Assert.Null(await f.GeneralNotes.CreateAsync(f.TaskId, new CreateTaskNoteRequest("x")));
    }

    [Fact]
    public async Task GeneralNote_Update_OnlyAuthorOrAdmin_LockedWhenTaskResolved()
    {
        using var f = await new Fixture().InitAsync();
        var note = await f.GeneralNotes.CreateAsync(f.TaskId, new CreateTaskNoteRequest("eski"));

        f.Env.As(WorkerB);
        await Assert.ThrowsAsync<ForbiddenException>(() => f.GeneralNotes.UpdateAsync(note!.Id, new UpdateTaskNoteRequest("x")));

        f.Env.As(WorkerA);
        Assert.Equal("yeni", (await f.GeneralNotes.UpdateAsync(note!.Id, new UpdateTaskNoteRequest("yeni")))!.Content);
        await Assert.ThrowsAsync<ValidationException>(() => f.GeneralNotes.UpdateAsync(note.Id, new UpdateTaskNoteRequest(" ")));

        var task = await f.Env.Context.Tasks.FirstAsync(t => t.Id == f.TaskId);
        task.IsResolved = true;
        await f.Env.Context.SaveChangesAsync();

        await Assert.ThrowsAsync<ForbiddenException>(() => f.GeneralNotes.UpdateAsync(note.Id, new UpdateTaskNoteRequest("kilitli")));
        f.Env.As(Admin);
        Assert.Equal("admin", (await f.GeneralNotes.UpdateAsync(note.Id, new UpdateTaskNoteRequest("admin")))!.Content);
    }

    [Fact]
    public async Task GeneralNote_Delete_SoftDeletes_OnlyAuthorOrAdmin()
    {
        using var f = await new Fixture().InitAsync();
        var note = await f.GeneralNotes.CreateAsync(f.TaskId, new CreateTaskNoteRequest("not"));

        f.Env.As(WorkerB);
        await Assert.ThrowsAsync<ForbiddenException>(() => f.GeneralNotes.DeleteAsync(note!.Id));

        f.Env.As(WorkerA);
        Assert.True(await f.GeneralNotes.DeleteAsync(note!.Id));
        var row = await f.Env.Context.TaskGeneralNotes.AsNoTracking().SingleAsync();
        Assert.NotNull(row.DeletedAt);
        Assert.Equal(WorkerA, row.DeletedByUserId);
        Assert.Empty((await f.GeneralNotes.GetForTaskAsync(f.TaskId))!);
        Assert.False(await f.GeneralNotes.DeleteAsync(note.Id));
    }

    [Fact]
    public async Task GeneralNote_Attachments_UploadAuthorOnly_ValidationRules_DeleteRemovesFile()
    {
        using var f = await new Fixture().InitAsync();
        var note = await f.GeneralNotes.CreateAsync(f.TaskId, new CreateTaskNoteRequest("not"));

        f.Env.As(Admin);
        await Assert.ThrowsAsync<ForbiddenException>(() => f.GeneralNotes.UploadAttachmentsAsync(note!.Id, TempUploads.Files(TempUploads.File())));

        f.Env.As(WorkerA);
        await Assert.ThrowsAsync<ValidationException>(() => f.GeneralNotes.UploadAttachmentsAsync(note!.Id, TempUploads.Files()));
        await Assert.ThrowsAsync<ValidationException>(() =>
            f.GeneralNotes.UploadAttachmentsAsync(note!.Id, TempUploads.Files(TempUploads.FakeLength("big.bin", 21L * 1024 * 1024))));
        var created = await f.GeneralNotes.UploadAttachmentsAsync(note!.Id, TempUploads.Files(TempUploads.File("x.txt", 3)));
        Assert.Equal(1, f.Uploads.FileCount);

        f.Env.As(WorkerB);
        await Assert.ThrowsAsync<ForbiddenException>(() => f.GeneralNotes.DeleteAttachmentAsync(created!.Single().Id));
        f.Env.As(WorkerA);
        Assert.True(await f.GeneralNotes.DeleteAttachmentAsync(created!.Single().Id));
        Assert.Equal(0, f.Uploads.FileCount);
    }

    [Fact]
    public async Task GeneralNote_Download_PrivateTask_OutsiderForbidden_AuthorAllowed()
    {
        using var f = await new Fixture().InitAsync(isPrivate: true);
        var note = await f.GeneralNotes.CreateAsync(f.TaskId, new CreateTaskNoteRequest("not"));
        var attachment = (await f.GeneralNotes.UploadAttachmentsAsync(note!.Id, TempUploads.Files(TempUploads.File("d.txt"))))!.Single();

        var ok = await f.GeneralNotes.GetAttachmentForDownloadAsync(attachment.Id);
        Assert.Equal("d.txt", ok!.Value.FileName);

        f.Env.As(Outsider);
        await Assert.ThrowsAsync<ForbiddenException>(() => f.GeneralNotes.GetAttachmentForDownloadAsync(attachment.Id));
    }
}
