using Backend.Common;
using Backend.Modules.ActivityLog;
using Backend.Modules.Auth;
using Backend.Modules.Notifications;
using Backend.Modules.Tasks;
using Xunit;

namespace Backend.Tests;

// Shared fixture for the Tasks tests. One FakeCurrentUserService is shared by every service
// so a test "switches the acting user" by calling As(...) between calls. Seeded users have
// fixed ids (ActivityLog/Notification FKs need real rows behind every acting user):
//   1 Admin, 2 TamYetki, 3 CalismaYetkisi, 4 CalismaYetkisi, 5 Ziyaretci, 6 CalismaYetkisi
// Seeded statuses (from AppDbContext HasData): 1 Yapilacak, 2 Devam Ediyor, 3 Bitti.
public sealed class TasksTestEnv : IDisposable
{
    public const int AdminId = 1, TamId = 2, WorkerA = 3, WorkerB = 4, VisitorId = 5, Outsider = 6;

    private readonly TestDatabase _test = new();
    public Backend.Data.AppDbContext Context => _test.Db;
    public FakeCurrentUserService Current { get; } = new() { UserId = AdminId, Role = Role.Admin };
    public TasksService Tasks { get; }
    public StatusesService Statuses { get; }

    public TasksTestEnv()
    {
        var users = new (int Id, Role Role)[]
        {
            (AdminId, Role.Admin), (TamId, Role.TamYetki), (WorkerA, Role.CalismaYetkisi),
            (WorkerB, Role.CalismaYetkisi), (VisitorId, Role.Ziyaretci), (Outsider, Role.CalismaYetkisi),
        };
        foreach (var (id, role) in users)
        {
            _test.Db.Users.Add(new User { Id = id, Email = $"u{id}@test.local", PasswordHash = "hash", Role = role, FirstName = $"Ad{id}", LastName = "Soyad" });
        }
        _test.Db.SaveChanges();

        Tasks = new TasksService(_test.Db, Current, new NotificationService(_test.Db), new ActivityLogService(_test.Db));
        Statuses = new StatusesService(_test.Db, Current);
    }

    // Switches the acting user (id + role) for the next service calls.
    public void As(int userId)
    {
        Current.UserId = userId;
        Current.Role = userId switch
        {
            AdminId => Role.Admin,
            TamId => Role.TamYetki,
            VisitorId => Role.Ziyaretci,
            _ => Role.CalismaYetkisi,
        };
    }

    public static CreateTaskRequest NewTask(string title = "Gorev", bool isRoutine = false, bool isPrivate = false,
        int[]? assignees = null, int? parentId = null, List<EditorGrantDto>? editors = null, int statusId = 1) =>
        new(title, statusId, Priority.Orta, null, null, (assignees ?? []).ToList(), parentId, isRoutine, null, null, editors, isPrivate);

    // Creates a task as the given user and returns it; switches back to the previous user afterwards.
    public async Task<TaskResponse> CreateAsAsync(int userId, CreateTaskRequest request)
    {
        var previous = Current.UserId;
        As(userId);
        var created = await Tasks.CreateAsync(request);
        As(previous);
        return created!;
    }

    public void Dispose() => _test.Dispose();
}

public class TasksServiceTests
{
    // ---------- 1. Gorunurluk ----------

    [Fact]
    public async Task GetAll_PublicTask_VisibleToUnrelatedUser()
    {
        using var env = new TasksTestEnv();
        await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask("Acik"));

        env.As(TasksTestEnv.Outsider);
        var all = await env.Tasks.GetAllAsync();

        Assert.Single(all);
    }

    [Fact]
    public async Task GetAll_PrivateTask_HiddenFromUnrelatedUser_VisibleToAssigneeAndAdmin()
    {
        using var env = new TasksTestEnv();
        await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask("Ozel", isPrivate: true, assignees: [TasksTestEnv.WorkerA]));

        env.As(TasksTestEnv.Outsider);
        Assert.Empty(await env.Tasks.GetAllAsync());

        env.As(TasksTestEnv.WorkerA);
        Assert.Single(await env.Tasks.GetAllAsync());

        env.As(TasksTestEnv.AdminId);
        Assert.Single(await env.Tasks.GetAllAsync());
    }

    [Fact]
    public async Task GetById_PrivateTask_VisibleToEditor_NotToUnrelated()
    {
        using var env = new TasksTestEnv();
        var task = await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask("Ozel", isPrivate: true,
            editors: [new EditorGrantDto(TasksTestEnv.WorkerB, Role.CalismaYetkisi)]));

        env.As(TasksTestEnv.WorkerB);
        Assert.NotNull(await env.Tasks.GetByIdAsync(task.Id));

        env.As(TasksTestEnv.Outsider);
        Assert.Null(await env.Tasks.GetByIdAsync(task.Id));
    }

    [Fact]
    public async Task GetById_PrivateParent_VisibleWhenUserCanSeeAChild()
    {
        using var env = new TasksTestEnv();
        var parent = await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask("Ozel Proje", isPrivate: true));
        await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask("Acik alt", parentId: parent.Id));

        env.As(TasksTestEnv.Outsider);

        Assert.NotNull(await env.Tasks.GetByIdAsync(parent.Id));
        var subs = await env.Tasks.GetSubTasksAsync(parent.Id);
        Assert.NotNull(subs);
        Assert.Single(subs!);
    }

    [Fact]
    public async Task GetById_PrivateParent_HiddenWhenNoVisibleChild()
    {
        using var env = new TasksTestEnv();
        var parent = await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask("Ozel Proje", isPrivate: true));
        await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask("Ozel alt", isPrivate: true, parentId: parent.Id));

        env.As(TasksTestEnv.Outsider);

        Assert.Null(await env.Tasks.GetByIdAsync(parent.Id));
        Assert.Null(await env.Tasks.GetSubTasksAsync(parent.Id));
    }

    [Fact]
    public async Task GetAll_ExcludesSubtasksUnlessRequested()
    {
        using var env = new TasksTestEnv();
        var parent = await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask("Proje"));
        await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask("Alt", parentId: parent.Id));

        Assert.Single(await env.Tasks.GetAllAsync());
        Assert.Equal(2, (await env.Tasks.GetAllAsync(includeSubtasks: true)).Count);
    }

    // ---------- 2. Olusturma yetkisi ----------

    [Fact]
    public async Task Create_TamYetki_Succeeds_AndRecordsCreator()
    {
        using var env = new TasksTestEnv();

        var task = await env.CreateAsAsync(TasksTestEnv.TamId, TasksTestEnv.NewTask("Benim"));

        Assert.Equal(TasksTestEnv.TamId, task.CreatedByUserId);
    }

    [Theory]
    [InlineData(TasksTestEnv.WorkerA)]
    [InlineData(TasksTestEnv.VisitorId)]
    public async Task Create_WithoutContentRole_IsForbidden(int userId)
    {
        using var env = new TasksTestEnv();
        env.As(userId);

        await Assert.ThrowsAsync<ForbiddenException>(() => env.Tasks.CreateAsync(TasksTestEnv.NewTask()));
    }

    [Fact]
    public async Task Create_Private_OnlyAdminAllowed()
    {
        using var env = new TasksTestEnv();

        var adminTask = await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask(isPrivate: true));
        Assert.True(adminTask.IsPrivate);

        env.As(TasksTestEnv.TamId);
        await Assert.ThrowsAsync<ForbiddenException>(() => env.Tasks.CreateAsync(TasksTestEnv.NewTask(isPrivate: true)));
    }

    [Fact]
    public async Task Create_UnknownStatus_ReturnsNull()
    {
        using var env = new TasksTestEnv();

        Assert.Null(await env.Tasks.CreateAsync(TasksTestEnv.NewTask(statusId: 999)));
    }

    [Fact]
    public async Task Create_UnknownParent_ThrowsInvalidParent()
    {
        using var env = new TasksTestEnv();

        await Assert.ThrowsAsync<InvalidParentTaskException>(() => env.Tasks.CreateAsync(TasksTestEnv.NewTask(parentId: 999)));
    }

    [Fact]
    public async Task Create_SubtaskUnderOthersParent_NonAdminIsForbidden_AdminAllowed()
    {
        using var env = new TasksTestEnv();
        var parent = await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask("Proje"));

        env.As(TasksTestEnv.TamId);
        await Assert.ThrowsAsync<ForbiddenException>(() => env.Tasks.CreateAsync(TasksTestEnv.NewTask("Alt", parentId: parent.Id)));

        var own = await env.CreateAsAsync(TasksTestEnv.TamId, TasksTestEnv.NewTask("Kendi projem"));
        var child = await env.CreateAsAsync(TasksTestEnv.TamId, TasksTestEnv.NewTask("Alt", parentId: own.Id));
        Assert.Equal(own.Id, child.ParentTaskId);

        env.As(TasksTestEnv.AdminId);
        Assert.NotNull(await env.Tasks.CreateAsync(TasksTestEnv.NewTask("Admin alt", parentId: own.Id)));
    }

    [Fact]
    public async Task Create_EditorGrantWithInvalidRole_ThrowsValidation()
    {
        using var env = new TasksTestEnv();
        var request = TasksTestEnv.NewTask(editors: [new EditorGrantDto(TasksTestEnv.WorkerA, Role.Admin)]);

        await Assert.ThrowsAsync<ValidationException>(() => env.Tasks.CreateAsync(request));
    }

    [Fact]
    public async Task Create_RoutineTask_SetsCreatorAsRequester()
    {
        using var env = new TasksTestEnv();

        var routine = await env.CreateAsAsync(TasksTestEnv.TamId, TasksTestEnv.NewTask("Gunluk", isRoutine: true));
        var normal = await env.CreateAsAsync(TasksTestEnv.TamId, TasksTestEnv.NewTask("Normal"));

        Assert.Equal(TasksTestEnv.TamId, routine.Requester?.Id);
        Assert.Null(normal.Requester);
    }

    // ---------- 2. Guncelleme yetkisi ----------

    private static UpdateTaskRequest UpdateFrom(TaskResponse t, string? title = null, int? statusId = null) =>
        new(title ?? t.Title, statusId ?? t.Status.Id, t.Priority, t.StartDate, t.EndDate,
            t.Assignees.Select(a => a.Id).ToList(), t.Requester?.Id, t.Description, t.DutyDescription);

    [Fact]
    public async Task Update_AdminAndTamYetki_CanEditAnyTask()
    {
        using var env = new TasksTestEnv();
        var task = await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask("Eski"));

        env.As(TasksTestEnv.TamId);
        var updated = await env.Tasks.UpdateAsync(task.Id, UpdateFrom(task, title: "Yeni"));

        Assert.Equal("Yeni", updated!.Title);
    }

    [Fact]
    public async Task Update_Creator_CanEditOwnTask_UnrelatedWorkerCannot()
    {
        using var env = new TasksTestEnv();
        var task = await env.CreateAsAsync(TasksTestEnv.TamId, TasksTestEnv.NewTask("Eski"));

        env.As(TasksTestEnv.WorkerA);
        await Assert.ThrowsAsync<ForbiddenException>(() => env.Tasks.UpdateAsync(task.Id, UpdateFrom(task, title: "Yeni")));
    }

    [Fact]
    public async Task Update_EditorGrant_AllowsWorkerToEdit()
    {
        using var env = new TasksTestEnv();
        var task = await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask("Eski",
            editors: [new EditorGrantDto(TasksTestEnv.WorkerA, Role.CalismaYetkisi)]));

        env.As(TasksTestEnv.WorkerA);
        var updated = await env.Tasks.UpdateAsync(task.Id, UpdateFrom(task, title: "Yeni"));

        Assert.Equal("Yeni", updated!.Title);
    }

    [Fact]
    public async Task Update_AssigneeOfNormalTask_CannotEdit()
    {
        using var env = new TasksTestEnv();
        var task = await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask("Normal", assignees: [TasksTestEnv.WorkerA]));

        env.As(TasksTestEnv.WorkerA);
        await Assert.ThrowsAsync<ForbiddenException>(() => env.Tasks.UpdateAsync(task.Id, UpdateFrom(task, statusId: 2)));
    }

    [Fact]
    public async Task Update_RoutineAssignee_CanChangeOnlyStatus()
    {
        using var env = new TasksTestEnv();
        var task = await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask("Gunluk", isRoutine: true, assignees: [TasksTestEnv.WorkerA]));

        env.As(TasksTestEnv.WorkerA);
        var updated = await env.Tasks.UpdateAsync(task.Id, UpdateFrom(task, statusId: 2));
        Assert.Equal(2, updated!.Status.Id);

        // Changing anything besides the status is still rejected.
        await Assert.ThrowsAsync<ForbiddenException>(() => env.Tasks.UpdateAsync(task.Id, UpdateFrom(task, title: "Baska", statusId: 2)));
    }

    [Fact]
    public async Task Update_RoutineAssigneeWhoIsVisitor_IsForbidden()
    {
        using var env = new TasksTestEnv();
        var task = await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask("Gunluk", isRoutine: true, assignees: [TasksTestEnv.VisitorId]));

        env.As(TasksTestEnv.VisitorId);
        await Assert.ThrowsAsync<ForbiddenException>(() => env.Tasks.UpdateAsync(task.Id, UpdateFrom(task, statusId: 2)));
    }

    [Fact]
    public async Task Update_UnknownStatus_ThrowsInvalidStatus_UnknownTask_ReturnsNull()
    {
        using var env = new TasksTestEnv();
        var task = await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask());

        await Assert.ThrowsAsync<InvalidStatusException>(() => env.Tasks.UpdateAsync(task.Id, UpdateFrom(task, statusId: 999)));
        Assert.Null(await env.Tasks.UpdateAsync(12345, UpdateFrom(task)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Create_And_Update_BlankTitle_ThrowsValidation(string blank)
    {
        using var env = new TasksTestEnv();
        env.As(TasksTestEnv.AdminId);
        await Assert.ThrowsAsync<ValidationException>(() => env.Tasks.CreateAsync(TasksTestEnv.NewTask(title: blank)));

        var task = await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask());
        await Assert.ThrowsAsync<ValidationException>(() => env.Tasks.UpdateAsync(task.Id, UpdateFrom(task, title: blank)));
    }

    [Fact]
    public async Task Update_ReplacesAssignees()
    {
        using var env = new TasksTestEnv();
        var task = await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask(assignees: [TasksTestEnv.WorkerA]));

        var request = UpdateFrom(task) with { AssigneeUserIds = [TasksTestEnv.WorkerB] };
        var updated = await env.Tasks.UpdateAsync(task.Id, request);

        Assert.Equal([TasksTestEnv.WorkerB], updated!.Assignees.Select(a => a.Id).ToArray());
    }

    // ---------- 2. Editor atama (SetEditors) ----------

    [Fact]
    public async Task SetEditors_ReplacesGrants_AndDuplicateUserKeepsLastRole()
    {
        using var env = new TasksTestEnv();
        var task = await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask(
            editors: [new EditorGrantDto(TasksTestEnv.WorkerA, Role.CalismaYetkisi)]));

        var result = await env.Tasks.SetEditorsAsync(task.Id, new SetTaskEditorsRequest([
            new EditorGrantDto(TasksTestEnv.WorkerB, Role.CalismaYetkisi),
            new EditorGrantDto(TasksTestEnv.WorkerB, Role.TamYetki),
        ]));

        var grant = Assert.Single(result!.EditorGrants);
        Assert.Equal(TasksTestEnv.WorkerB, grant.User.Id);
        Assert.Equal(Role.TamYetki, grant.Role);
    }

    [Fact]
    public async Task SetEditors_InvalidRole_ThrowsValidation_UnknownTask_ReturnsNull()
    {
        using var env = new TasksTestEnv();
        var task = await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask());

        await Assert.ThrowsAsync<ValidationException>(() =>
            env.Tasks.SetEditorsAsync(task.Id, new SetTaskEditorsRequest([new EditorGrantDto(TasksTestEnv.WorkerA, Role.Ziyaretci)])));
        Assert.Null(await env.Tasks.SetEditorsAsync(999, new SetTaskEditorsRequest([])));
    }

    [Fact]
    public async Task SetEditors_NewEditorCanThenSeePrivateTask_RemovedEditorCannot()
    {
        using var env = new TasksTestEnv();
        var task = await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask(isPrivate: true));

        await env.Tasks.SetEditorsAsync(task.Id, new SetTaskEditorsRequest([new EditorGrantDto(TasksTestEnv.WorkerA, Role.CalismaYetkisi)]));
        env.As(TasksTestEnv.WorkerA);
        Assert.NotNull(await env.Tasks.GetByIdAsync(task.Id));

        env.As(TasksTestEnv.AdminId);
        await env.Tasks.SetEditorsAsync(task.Id, new SetTaskEditorsRequest([]));
        env.As(TasksTestEnv.WorkerA);
        Assert.Null(await env.Tasks.GetByIdAsync(task.Id));
    }

    // ---------- 5. Soft delete ----------

    [Fact]
    public async Task Delete_SoftDeletes_AndHidesTask()
    {
        using var env = new TasksTestEnv();
        var task = await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask());

        Assert.True(await env.Tasks.DeleteAsync(task.Id));

        var row = await env.Context.Tasks.FindAsync(task.Id);
        Assert.NotNull(row);
        Assert.NotNull(row!.DeletedAt);
        Assert.Equal(TasksTestEnv.AdminId, row.DeletedByUserId);
        Assert.Null(await env.Tasks.GetByIdAsync(task.Id));
        Assert.Empty(await env.Tasks.GetAllAsync());
    }

    [Fact]
    public async Task Delete_CascadesToSubtasks()
    {
        using var env = new TasksTestEnv();
        var parent = await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask("Proje"));
        var child = await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask("Alt", parentId: parent.Id));

        await env.Tasks.DeleteAsync(parent.Id);

        Assert.NotNull((await env.Context.Tasks.FindAsync(child.Id))!.DeletedAt);
        Assert.Null(await env.Tasks.GetByIdAsync(child.Id));
    }

    [Fact]
    public async Task Delete_UnknownOrAlreadyDeleted_ReturnsFalse()
    {
        using var env = new TasksTestEnv();
        var task = await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask());

        Assert.False(await env.Tasks.DeleteAsync(999));
        Assert.True(await env.Tasks.DeleteAsync(task.Id));
        Assert.False(await env.Tasks.DeleteAsync(task.Id));
    }

    [Fact]
    public async Task Delete_WorkerWhoDidNotCreateIt_IsForbidden_TamYetkiAllowed()
    {
        using var env = new TasksTestEnv();
        var task = await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask(assignees: [TasksTestEnv.WorkerA]));

        env.As(TasksTestEnv.WorkerA);
        await Assert.ThrowsAsync<ForbiddenException>(() => env.Tasks.DeleteAsync(task.Id));

        env.As(TasksTestEnv.TamId);
        Assert.True(await env.Tasks.DeleteAsync(task.Id));
    }

    [Fact]
    public async Task Update_DeletedTask_ReturnsNull()
    {
        using var env = new TasksTestEnv();
        var task = await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask());
        await env.Tasks.DeleteAsync(task.Id);

        Assert.Null(await env.Tasks.UpdateAsync(task.Id, UpdateFrom(task)));
    }

    // ---------- 3. Sonuclandirma (gunluk is) ----------

    private static async Task<TaskResponse> RoutineAsync(TasksTestEnv env, params int[] assignees) =>
        await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask("Gunluk", isRoutine: true, assignees: assignees));

    [Fact]
    public async Task ResolveMine_WithReport_MarksOwnResolution_TrimsReport()
    {
        using var env = new TasksTestEnv();
        var task = await RoutineAsync(env, TasksTestEnv.WorkerA, TasksTestEnv.WorkerB);

        env.As(TasksTestEnv.WorkerA);
        var result = await env.Tasks.SetMyResolutionAsync(task.Id, new SetMyResolutionRequest(true, "  tamam  "));

        var mine = result!.Resolutions.Single(r => r.UserId == TasksTestEnv.WorkerA);
        Assert.True(mine.IsResolved);
        Assert.Equal("tamam", mine.Report);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ResolveMine_WithoutReport_ThrowsValidation_ForNonAdmin(string? report)
    {
        using var env = new TasksTestEnv();
        var task = await RoutineAsync(env, TasksTestEnv.WorkerA);

        env.As(TasksTestEnv.WorkerA);
        await Assert.ThrowsAsync<ValidationException>(() => env.Tasks.SetMyResolutionAsync(task.Id, new SetMyResolutionRequest(true, report)));
    }

    [Fact]
    public async Task ResolveMine_AdminAssignee_DoesNotNeedReport()
    {
        using var env = new TasksTestEnv();
        var task = await RoutineAsync(env, TasksTestEnv.AdminId);

        var result = await env.Tasks.SetMyResolutionAsync(task.Id, new SetMyResolutionRequest(true));

        Assert.True(result!.IsResolved);
    }

    [Fact]
    public async Task ResolveMine_NonAssignee_IsForbidden()
    {
        using var env = new TasksTestEnv();
        var task = await RoutineAsync(env, TasksTestEnv.WorkerA);

        env.As(TasksTestEnv.Outsider);
        await Assert.ThrowsAsync<ForbiddenException>(() => env.Tasks.SetMyResolutionAsync(task.Id, new SetMyResolutionRequest(true, "rapor")));
    }

    [Fact]
    public async Task ResolveMine_NonRoutineTask_ReturnsNull()
    {
        using var env = new TasksTestEnv();
        var task = await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask(assignees: [TasksTestEnv.WorkerA]));

        env.As(TasksTestEnv.WorkerA);
        Assert.Null(await env.Tasks.SetMyResolutionAsync(task.Id, new SetMyResolutionRequest(true, "rapor")));
    }

    [Fact]
    public async Task ResolveMine_TaskResolvesOnlyWhenEveryAssigneeResolved()
    {
        using var env = new TasksTestEnv();
        var task = await RoutineAsync(env, TasksTestEnv.WorkerA, TasksTestEnv.WorkerB);

        env.As(TasksTestEnv.WorkerA);
        var afterFirst = await env.Tasks.SetMyResolutionAsync(task.Id, new SetMyResolutionRequest(true, "a"));
        Assert.False(afterFirst!.IsResolved);

        env.As(TasksTestEnv.WorkerB);
        var afterSecond = await env.Tasks.SetMyResolutionAsync(task.Id, new SetMyResolutionRequest(true, "b"));
        Assert.True(afterSecond!.IsResolved);
        Assert.NotNull(afterSecond.ResolvedAt);
    }

    [Fact]
    public async Task ResolveMine_ReopeningOwnResolution_ReopensTask_AndClearsReport()
    {
        using var env = new TasksTestEnv();
        var task = await RoutineAsync(env, TasksTestEnv.WorkerA);

        env.As(TasksTestEnv.WorkerA);
        await env.Tasks.SetMyResolutionAsync(task.Id, new SetMyResolutionRequest(true, "bitti"));
        var reopened = await env.Tasks.SetMyResolutionAsync(task.Id, new SetMyResolutionRequest(false));

        Assert.False(reopened!.IsResolved);
        Assert.Null(reopened.ResolvedAt);
        var mine = reopened.Resolutions.Single(r => r.UserId == TasksTestEnv.WorkerA);
        Assert.False(mine.IsResolved);
        Assert.Null(mine.Report);
    }

    // ---------- 3. Zorla sonuclandirma / yeniden acma ----------

    [Fact]
    public async Task ForceResolve_Admin_ResolvesRoutineTask_WithNoteAndResolver()
    {
        using var env = new TasksTestEnv();
        var task = await RoutineAsync(env, TasksTestEnv.WorkerA, TasksTestEnv.WorkerB);

        var result = await env.Tasks.ForceResolveAsync(task.Id, new ForceResolveRequest(true, "yonetici notu"));

        Assert.True(result!.IsResolved);
        Assert.Equal("yonetici notu", result.ResultNote);
        Assert.Equal(TasksTestEnv.AdminId, result.ResolvedBy?.Id);
        Assert.Null(result.ReopenedAt);
    }

    [Fact]
    public async Task ForceResolve_Admin_Reopen_SetsReopenedFields_AndClearsResolution()
    {
        using var env = new TasksTestEnv();
        var task = await RoutineAsync(env, TasksTestEnv.WorkerA);
        await env.Tasks.ForceResolveAsync(task.Id, new ForceResolveRequest(true, "not"));

        var result = await env.Tasks.ForceResolveAsync(task.Id, new ForceResolveRequest(false));

        Assert.False(result!.IsResolved);
        Assert.Null(result.ResultNote);
        Assert.Null(result.ResolvedBy);
        Assert.NotNull(result.ReopenedAt);
        Assert.Equal(TasksTestEnv.AdminId, result.ReopenedBy?.Id);
    }

    [Theory]
    [InlineData(TasksTestEnv.TamId)]
    [InlineData(TasksTestEnv.WorkerA)]
    public async Task ForceResolve_NonAdmin_IsForbidden(int userId)
    {
        using var env = new TasksTestEnv();
        var task = await RoutineAsync(env, TasksTestEnv.WorkerA);

        env.As(userId);
        await Assert.ThrowsAsync<ForbiddenException>(() => env.Tasks.ForceResolveAsync(task.Id, new ForceResolveRequest(true, "x")));
    }

    [Fact]
    public async Task ForceResolve_NonRoutineOrUnknownTask_ReturnsNull()
    {
        using var env = new TasksTestEnv();
        var normal = await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask());

        Assert.Null(await env.Tasks.ForceResolveAsync(normal.Id, new ForceResolveRequest(true, "x")));
        Assert.Null(await env.Tasks.ForceResolveAsync(999, new ForceResolveRequest(true, "x")));
    }

    // ---------- 5. Durum (Status) CRUD ----------

    [Fact]
    public async Task Statuses_GetAll_ReturnsSeededStatusesInOrder()
    {
        using var env = new TasksTestEnv();

        var all = await env.Statuses.GetAllAsync();

        Assert.Equal([1, 2, 3], all.Select(s => s.Order).ToArray());
    }

    [Fact]
    public async Task Statuses_Create_AppendsAfterHighestOrder_ForTamYetki()
    {
        using var env = new TasksTestEnv();
        env.As(TasksTestEnv.TamId);

        var created = await env.Statuses.CreateAsync(new CreateStatusRequest("Beklemede"));

        Assert.Equal("Beklemede", created.Name);
        Assert.Equal(4, created.Order);
    }

    [Theory]
    [InlineData(TasksTestEnv.WorkerA)]
    [InlineData(TasksTestEnv.VisitorId)]
    public async Task Statuses_Mutations_AreForbiddenWithoutContentRole(int userId)
    {
        using var env = new TasksTestEnv();
        env.As(userId);

        await Assert.ThrowsAsync<ForbiddenException>(() => env.Statuses.CreateAsync(new CreateStatusRequest("X")));
        await Assert.ThrowsAsync<ForbiddenException>(() => env.Statuses.UpdateAsync(1, new UpdateStatusRequest("X")));
        await Assert.ThrowsAsync<ForbiddenException>(() => env.Statuses.SetColorAsync(1, "#fff"));
        await Assert.ThrowsAsync<ForbiddenException>(() => env.Statuses.DeleteAsync(1));
    }

    [Fact]
    public async Task Statuses_UpdateAndSetColor_ChangeValues_UnknownIdReturnsNull()
    {
        using var env = new TasksTestEnv();

        var renamed = await env.Statuses.UpdateAsync(1, new UpdateStatusRequest("Yeni Ad"));
        var colored = await env.Statuses.SetColorAsync(1, "#ff0000");

        Assert.Equal("Yeni Ad", renamed!.Name);
        Assert.Equal("#ff0000", colored!.Color);
        Assert.Null(await env.Statuses.UpdateAsync(999, new UpdateStatusRequest("X")));
        Assert.Null(await env.Statuses.SetColorAsync(999, "#fff"));
    }

    [Fact]
    public async Task Statuses_Delete_UnusedStatus_Deleted_UnknownIsNotFound()
    {
        using var env = new TasksTestEnv();

        Assert.Equal(DeleteStatusResult.Deleted, await env.Statuses.DeleteAsync(3));
        Assert.Equal(DeleteStatusResult.NotFound, await env.Statuses.DeleteAsync(999));
        Assert.Equal(2, (await env.Statuses.GetAllAsync()).Count);
    }

    [Fact]
    public async Task Statuses_Delete_InUse_IsRejected()
    {
        using var env = new TasksTestEnv();
        await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask(statusId: 2));

        Assert.Equal(DeleteStatusResult.InUse, await env.Statuses.DeleteAsync(2));
        Assert.Equal(3, (await env.Statuses.GetAllAsync()).Count);
    }

    [Fact]
    public async Task Statuses_Delete_LastRemaining_IsRejected()
    {
        using var env = new TasksTestEnv();
        await env.Statuses.DeleteAsync(2);
        await env.Statuses.DeleteAsync(3);

        Assert.Equal(DeleteStatusResult.LastRemaining, await env.Statuses.DeleteAsync(1));
        Assert.Single(await env.Statuses.GetAllAsync());
    }
}
