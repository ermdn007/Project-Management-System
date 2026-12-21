using Backend.Common;
using Backend.Modules.ActivityLog;
using Backend.Modules.Auth;
using Backend.Modules.CustomTable;
using Backend.Modules.RoutineWorkLog;
using Backend.Modules.Notifications;
using Backend.Modules.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;

namespace Backend.Tests;

// Shared helpers for the CustomTable / RoutineWorkLog / Reports / TaskNotes / Tags / Trash
// tests. They sit on top of TasksTestEnv (fixed users 1..6, As(userId), shared fake current user).
public static class ModuleSeed
{
    // Inserts a task straight into the database so a test controls creator / assignees /
    // editors exactly, without going through TasksService permission rules.
    // workEditors get a Çalışma Yetkisi grant, tamEditors a Tam Yetki grant (task-scoped).
    public static async Task<TaskItem> TaskAsync(
        TasksTestEnv env,
        int creatorId = TasksTestEnv.AdminId,
        string title = "Gorev",
        bool isRoutine = false,
        bool isPrivate = false,
        int[]? assignees = null,
        int[]? workEditors = null,
        int[]? tamEditors = null,
        int? parentId = null)
    {
        var db = env.Context;
        var task = new TaskItem
        {
            Title = title,
            StatusId = 1,
            CreatedByUserId = creatorId,
            IsRoutine = isRoutine,
            IsPrivate = isPrivate,
            ParentTaskId = parentId,
        };

        foreach (var id in assignees ?? [])
        {
            task.Assignees.Add(await db.Users.FirstAsync(u => u.Id == id));
        }

        foreach (var id in (workEditors ?? []).Concat(tamEditors ?? []))
        {
            task.Editors.Add(await db.Users.FirstAsync(u => u.Id == id));
        }

        db.Tasks.Add(task);
        await db.SaveChangesAsync();

        foreach (var id in workEditors ?? [])
        {
            db.TaskEditorGrants.Add(new TaskEditorGrant { TaskItemId = task.Id, UserId = id, Role = Role.CalismaYetkisi });
        }
        foreach (var id in tamEditors ?? [])
        {
            db.TaskEditorGrants.Add(new TaskEditorGrant { TaskItemId = task.Id, UserId = id, Role = Role.TamYetki });
        }
        await db.SaveChangesAsync();

        return task;
    }

    public static CustomTableService Table(TasksTestEnv env) =>
        new(env.Context, env.Current, new ActivityLogService(env.Context));

    public static RoutineWorkLogService WorkLogs(TasksTestEnv env) =>
        new(env.Context, env.Current, new NotificationService(env.Context), new ActivityLogService(env.Context));

    // Soft-deletes a task the way TasksService does (DeletedAt + DeletedByUserId).
    public static async Task SoftDeleteTaskAsync(TasksTestEnv env, int taskId, int byUserId)
    {
        var task = await env.Context.Tasks.FirstAsync(t => t.Id == taskId);
        task.DeletedAt = DateTime.UtcNow;
        task.DeletedByUserId = byUserId;
        await env.Context.SaveChangesAsync();
    }
}

// FileStorageService writing into a throwaway temp folder (never the real Backend/Uploads).
public sealed class TempUploads : IDisposable
{
    private sealed class FakeEnv(string root) : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "Tests";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = root;
        public string EnvironmentName { get; set; } = "Test";
        public string ContentRootPath { get; set; } = root;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    public string Root { get; } = Path.Combine(Path.GetTempPath(), "pms-tests-" + Guid.NewGuid().ToString("N"));
    public FileStorageService Storage { get; }
    public string UploadsDir => Path.Combine(Root, "Uploads");

    public TempUploads()
    {
        Directory.CreateDirectory(Root);
        Storage = new FileStorageService(new FakeEnv(Root));
    }

    public int FileCount => Directory.GetFiles(UploadsDir).Length;

    public static IFormFile File(string name = "a.txt", int bytes = 10)
    {
        // İçerik uzantıyla uyumlu başlık taşır (B-07: dosya türü ve içerik denetlenir); gerisi 'x'.
        var content = new byte[bytes];
        Array.Fill(content, (byte)'x');
        var header = Path.GetExtension(name).ToLowerInvariant() switch
        {
            ".pdf" => "%PDF-1.4"u8.ToArray(),
            ".png" => new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A },
            ".jpg" or ".jpeg" => new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 },
            ".zip" or ".docx" or ".xlsx" or ".pptx" => new byte[] { 0x50, 0x4B, 0x03, 0x04 },
            _ => Array.Empty<byte>(),
        };
        header.AsSpan(0, Math.Min(header.Length, bytes)).CopyTo(content);
        return new FormFile(new MemoryStream(content), 0, bytes, "files", name) { Headers = new HeaderDictionary(), ContentType = "application/octet-stream" };
    }

    // İçeriği elle verilen dosya (sahte uzantı / içerik uyuşmazlığı testleri için).
    public static IFormFile FileWithContent(string name, byte[] content) =>
        new FormFile(new MemoryStream(content), 0, content.Length, "files", name) { Headers = new HeaderDictionary(), ContentType = "image/png" };

    // Claims a length without allocating it: SaveAsync rejects on Length before reading the stream.
    public static IFormFile FakeLength(string name, long length) =>
        new FormFile(new MemoryStream(new byte[1]), 0, length, "files", name) { Headers = new HeaderDictionary(), ContentType = "text/plain" };

    public static IFormFileCollection Files(params IFormFile[] files)
    {
        var collection = new FormFileCollection();
        collection.AddRange(files);
        return collection;
    }

    public void Dispose()
    {
        try { Directory.Delete(Root, true); } catch { /* best effort */ }
    }
}
