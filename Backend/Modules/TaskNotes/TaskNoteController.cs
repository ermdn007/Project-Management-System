using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Modules.TaskNotes;

[ApiController]
[Authorize]
[Route("api/tasks/{taskId:int}/worklogs/{workLogId:int}/notes")]
public class TaskNoteController(TaskNoteService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<TaskNoteResponse>>> GetAll(int taskId, int workLogId)
    {
        var result = await service.GetForLogAsync(workLogId);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<TaskNoteResponse>> Create(int taskId, int workLogId, CreateTaskNoteRequest request)
    {
        var result = await service.CreateAsync(workLogId, request);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<TaskNoteResponse>> Update(int taskId, int workLogId, int id, UpdateTaskNoteRequest request)
    {
        var result = await service.UpdateAsync(id, request);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int taskId, int workLogId, int id)
    {
        var deleted = await service.DeleteAsync(id);
        if (!deleted)
        {
            return NotFound();
        }

        return NoContent();
    }

    [HttpPost("{id:int}/attachments")]
    public async Task<ActionResult<List<AttachmentResponse>>> UploadAttachments(int taskId, int workLogId, int id, [FromForm] IFormFileCollection files)
    {
        var result = await service.UploadAttachmentsAsync(id, files);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpGet("{id:int}/attachments/{attachmentId:int}/download")]
    public async Task<IActionResult> DownloadAttachment(int taskId, int workLogId, int id, int attachmentId)
    {
        var file = await service.GetAttachmentForDownloadAsync(attachmentId);
        if (file is null)
        {
            return NotFound();
        }

        var (physicalPath, fileName, contentType) = file.Value;
        var stream = System.IO.File.OpenRead(physicalPath);
        return File(stream, contentType, fileName);
    }

    [HttpDelete("{id:int}/attachments/{attachmentId:int}")]
    public async Task<IActionResult> DeleteAttachment(int taskId, int workLogId, int id, int attachmentId)
    {
        var deleted = await service.DeleteAttachmentAsync(attachmentId);
        if (!deleted)
        {
            return NotFound();
        }

        return NoContent();
    }
}
