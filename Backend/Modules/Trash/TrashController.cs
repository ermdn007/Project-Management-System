using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Modules.Trash;

[ApiController]
[Authorize]
[Route("api/trash")]
public class TrashController(TrashService trashService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<TrashItemResponse>>> GetAll()
    {
        return Ok(await trashService.GetAllAsync());
    }

    [HttpPost("tasks/{id:int}/restore")]
    public async Task<IActionResult> RestoreTask(int id)
    {
        var restored = await trashService.RestoreTaskAsync(id);
        return restored ? NoContent() : NotFound();
    }

    [HttpPost("worklogs/{id:int}/restore")]
    public async Task<IActionResult> RestoreWorkLog(int id)
    {
        var restored = await trashService.RestoreWorkLogAsync(id);
        return restored ? NoContent() : NotFound();
    }

    [HttpPost("subtables/{rowId:int}/restore")]
    public async Task<IActionResult> RestoreSubTable(int rowId)
    {
        var restored = await trashService.RestoreSubTableAsync(rowId);
        return restored ? NoContent() : NotFound();
    }

    [HttpPost("tables/{taskId:int}/restore")]
    public async Task<IActionResult> RestoreTable(int taskId)
    {
        var restored = await trashService.RestoreTableAsync(taskId);
        return restored ? NoContent() : NotFound();
    }

    [HttpPost("generalnotes/{id:int}/restore")]
    public async Task<IActionResult> RestoreGeneralNote(int id)
    {
        var restored = await trashService.RestoreGeneralNoteAsync(id);
        return restored ? NoContent() : NotFound();
    }

    [HttpPost("lognotes/{id:int}/restore")]
    public async Task<IActionResult> RestoreLogNote(int id)
    {
        var restored = await trashService.RestoreLogNoteAsync(id);
        return restored ? NoContent() : NotFound();
    }

    [HttpDelete("tasks/{id:int}")]
    public async Task<IActionResult> PurgeTask(int id)
    {
        var purged = await trashService.PurgeTaskAsync(id);
        return purged ? NoContent() : NotFound();
    }

    [HttpDelete("worklogs/{id:int}")]
    public async Task<IActionResult> PurgeWorkLog(int id)
    {
        var purged = await trashService.PurgeWorkLogAsync(id);
        return purged ? NoContent() : NotFound();
    }

    [HttpDelete("subtables/{rowId:int}")]
    public async Task<IActionResult> PurgeSubTable(int rowId)
    {
        var purged = await trashService.PurgeSubTableAsync(rowId);
        return purged ? NoContent() : NotFound();
    }

    [HttpDelete("tables/{taskId:int}")]
    public async Task<IActionResult> PurgeTable(int taskId)
    {
        var purged = await trashService.PurgeTableAsync(taskId);
        return purged ? NoContent() : NotFound();
    }

    [HttpDelete("generalnotes/{id:int}")]
    public async Task<IActionResult> PurgeGeneralNote(int id)
    {
        var purged = await trashService.PurgeGeneralNoteAsync(id);
        return purged ? NoContent() : NotFound();
    }

    [HttpDelete("lognotes/{id:int}")]
    public async Task<IActionResult> PurgeLogNote(int id)
    {
        var purged = await trashService.PurgeLogNoteAsync(id);
        return purged ? NoContent() : NotFound();
    }

    [HttpDelete]
    public async Task<IActionResult> EmptyTrash()
    {
        await trashService.EmptyTrashAsync();
        return NoContent();
    }
}
