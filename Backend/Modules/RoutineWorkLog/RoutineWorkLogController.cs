using Backend.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Modules.RoutineWorkLog;

[ApiController]
[Authorize]
[Route("api/tasks/{taskId:int}/worklogs")]
public class RoutineWorkLogController(RoutineWorkLogService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<WorkLogResponse>>> GetAll(int taskId)
    {
        var result = await service.GetForTaskAsync(taskId);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<WorkLogResponse>> Create(int taskId, CreateWorkLogRequest request)
    {
        var result = await service.CreateAsync(taskId, request);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<WorkLogResponse>> Update(int taskId, int id, UpdateWorkLogRequest request)
    {
        var result = await service.UpdateAsync(id, request);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpPut("{id:int}/status/me")]
    public async Task<ActionResult<WorkLogResponse>> UpdateStatusMine(int taskId, int id, SetMyLogResolutionRequest request)
    {
        try
        {
            var result = await service.SetMyResolutionAsync(id, request);
            if (result is null)
            {
                return NotFound();
            }

            return Ok(result);
        }
        catch (ValidationException ex)
        {
            return BadRequest(ApiErrorBody.FromValidation(ex));
        }
    }

    [HttpPut("{id:int}/status/force")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<WorkLogResponse>> UpdateStatusForce(int taskId, int id, ForceResolveLogRequest request)
    {
        var result = await service.ForceResolveAsync(id, request);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int taskId, int id)
    {
        var deleted = await service.DeleteAsync(id);
        if (!deleted)
        {
            return NotFound();
        }

        return NoContent();
    }
}
