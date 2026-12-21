using Backend.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Modules.Tasks;

[ApiController]
[Authorize]
[Route("api/statuses")]
public class StatusesController(StatusesService statusesService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<StatusResponse>>> GetAll()
    {
        return Ok(await statusesService.GetAllAsync());
    }

    [HttpPost]
    public async Task<ActionResult<StatusResponse>> Create(CreateStatusRequest request)
    {
        return Ok(await statusesService.CreateAsync(request));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<StatusResponse>> Update(int id, UpdateStatusRequest request)
    {
        var result = await statusesService.UpdateAsync(id, request);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpPut("{id:int}/color")]
    public async Task<ActionResult<StatusResponse>> SetColor(int id, SetStatusColorRequest request)
    {
        var result = await statusesService.SetColorAsync(id, request.Color);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await statusesService.DeleteAsync(id);
        return result switch
        {
            DeleteStatusResult.Deleted => NoContent(),
            DeleteStatusResult.NotFound => NotFound(),
            DeleteStatusResult.LastRemaining => Conflict(ApiErrorBody.Create("status.lastRemaining", "The last status cannot be deleted.")),
            DeleteStatusResult.InUse => Conflict(ApiErrorBody.Create("status.inUse", "There are tasks assigned to this status; move them first.")),
            _ => Conflict(),
        };
    }
}
