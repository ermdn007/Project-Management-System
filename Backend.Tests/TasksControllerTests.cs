using Backend.Modules.Tasks;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace Backend.Tests;

// Controller layer only: the exception/null -> HTTP status mapping. Business rules are in TasksServiceTests.
public class TasksControllerTests
{
    private static UpdateTaskRequest UpdateOf(TaskResponse t, int statusId) =>
        new(t.Title, statusId, t.Priority, t.StartDate, t.EndDate, t.Assignees.Select(a => a.Id).ToList());

    [Fact]
    public async Task Create_ValidRequest_ReturnsOk()
    {
        using var env = new TasksTestEnv();
        var controller = new TasksController(env.Tasks);

        var result = await controller.Create(TasksTestEnv.NewTask());

        Assert.IsType<OkObjectResult>(result.Result);
    }

    [Fact]
    public async Task Create_UnknownStatus_ReturnsBadRequest()
    {
        using var env = new TasksTestEnv();
        var controller = new TasksController(env.Tasks);

        var result = await controller.Create(TasksTestEnv.NewTask(statusId: 999));

        Assert.IsType<BadRequestObjectResult>(result.Result);
    }

    [Fact]
    public async Task Create_UnknownParent_ReturnsBadRequest()
    {
        using var env = new TasksTestEnv();
        var controller = new TasksController(env.Tasks);

        var result = await controller.Create(TasksTestEnv.NewTask(parentId: 999));

        Assert.IsType<BadRequestObjectResult>(result.Result);
    }

    [Fact]
    public async Task GetById_Unknown_ReturnsNotFound_Existing_ReturnsOk()
    {
        using var env = new TasksTestEnv();
        var task = await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask());
        var controller = new TasksController(env.Tasks);

        Assert.IsType<NotFoundResult>((await controller.GetById(999)).Result);
        Assert.IsType<OkObjectResult>((await controller.GetById(task.Id)).Result);
    }

    [Fact]
    public async Task GetSubTasks_UnknownParent_ReturnsNotFound()
    {
        using var env = new TasksTestEnv();
        var controller = new TasksController(env.Tasks);

        Assert.IsType<NotFoundResult>((await controller.GetSubTasks(999)).Result);
    }

    [Fact]
    public async Task Update_UnknownStatus_ReturnsBadRequest_UnknownTask_ReturnsNotFound()
    {
        using var env = new TasksTestEnv();
        var task = await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask());
        var controller = new TasksController(env.Tasks);

        Assert.IsType<BadRequestObjectResult>((await controller.Update(task.Id, UpdateOf(task, 999))).Result);
        Assert.IsType<NotFoundResult>((await controller.Update(999, UpdateOf(task, 1))).Result);
    }

    [Fact]
    public async Task ResolveMine_MissingReport_ReturnsBadRequest()
    {
        using var env = new TasksTestEnv();
        var task = await env.CreateAsAsync(TasksTestEnv.AdminId,
            TasksTestEnv.NewTask(isRoutine: true, assignees: [TasksTestEnv.WorkerA]));
        env.As(TasksTestEnv.WorkerA);
        var controller = new TasksController(env.Tasks);

        var result = await controller.ResolveMine(task.Id, new SetMyResolutionRequest(true, null));

        Assert.IsType<BadRequestObjectResult>(result.Result);
    }

    [Fact]
    public async Task ResolveMine_WithReport_ReturnsOk()
    {
        using var env = new TasksTestEnv();
        var task = await env.CreateAsAsync(TasksTestEnv.AdminId,
            TasksTestEnv.NewTask(isRoutine: true, assignees: [TasksTestEnv.WorkerA]));
        env.As(TasksTestEnv.WorkerA);
        var controller = new TasksController(env.Tasks);

        var result = await controller.ResolveMine(task.Id, new SetMyResolutionRequest(true, "bitti"));

        Assert.IsType<OkObjectResult>(result.Result);
    }

    [Fact]
    public async Task SetEditors_UnknownTask_ReturnsNotFound_Existing_ReturnsOk()
    {
        using var env = new TasksTestEnv();
        var task = await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask());
        var controller = new TasksController(env.Tasks);

        Assert.IsType<NotFoundResult>((await controller.SetEditors(999, new SetTaskEditorsRequest([]))).Result);
        Assert.IsType<OkObjectResult>((await controller.SetEditors(task.Id, new SetTaskEditorsRequest([]))).Result);
    }

    [Fact]
    public async Task Delete_Existing_ReturnsNoContent_ThenNotFound()
    {
        using var env = new TasksTestEnv();
        var task = await env.CreateAsAsync(TasksTestEnv.AdminId, TasksTestEnv.NewTask());
        var controller = new TasksController(env.Tasks);

        Assert.IsType<NoContentResult>(await controller.Delete(task.Id));
        Assert.IsType<NotFoundResult>(await controller.Delete(task.Id));
    }
}
