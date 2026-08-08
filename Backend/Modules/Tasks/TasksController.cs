using Backend.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Modules.Tasks;

[ApiController]
[Authorize]
[Route("api/tasks")]
public class TasksController(TasksService tasksService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<TaskResponse>>> GetAll([FromQuery] bool includeSubtasks = false)
    {
        return Ok(await tasksService.GetAllAsync(includeSubtasks));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TaskResponse>> GetById(int id)
    {
        var result = await tasksService.GetByIdAsync(id);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpGet("{id:int}/subtasks")]
    public async Task<ActionResult<List<TaskResponse>>> GetSubTasks(int id)
    {
        var result = await tasksService.GetSubTasksAsync(id);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<TaskResponse>> Create(CreateTaskRequest request)
    {
        try
        {
            var result = await tasksService.CreateAsync(request);
            if (result is null)
            {
                return BadRequest(new { message = "Geçersiz durum (status) seçildi." });
            }

            return Ok(result);
        }
        catch (InvalidParentTaskException)
        {
            return BadRequest(new { message = "Geçersiz üst görev (parent task) seçildi." });
        }
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<TaskResponse>> Update(int id, UpdateTaskRequest request)
    {
        try
        {
            var result = await tasksService.UpdateAsync(id, request);
            if (result is null)
            {
                return NotFound();
            }

            return Ok(result);
        }
        catch (InvalidStatusException)
        {
            return BadRequest(new { message = "Geçersiz durum (status) seçildi." });
        }
    }

    [HttpPut("{id:int}/editors")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<TaskResponse>> SetEditors(int id, SetTaskEditorsRequest request)
    {
        var result = await tasksService.SetEditorsAsync(id, request);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpPut("{id:int}/resolve/me")]
    public async Task<ActionResult<TaskResponse>> ResolveMine(int id, SetMyResolutionRequest request)
    {
        try
        {
            var result = await tasksService.SetMyResolutionAsync(id, request);
            if (result is null)
            {
                return NotFound();
            }

            return Ok(result);
        }
        catch (ValidationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id:int}/resolve/force")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<TaskResponse>> ResolveForce(int id, ForceResolveRequest request)
    {
        var result = await tasksService.ForceResolveAsync(id, request);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await tasksService.DeleteAsync(id);
        if (!deleted)
        {
            return NotFound();
        }

        return NoContent();
    }
}
