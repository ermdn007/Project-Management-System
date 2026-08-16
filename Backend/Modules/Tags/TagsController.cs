using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Modules.Tags;

[ApiController]
[Authorize]
[Route("api/tags")]
public class TagsController(TagsService tagsService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<TagDto>>> GetAll()
    {
        return Ok(await tagsService.GetAllAsync());
    }

    [HttpGet("report")]
    public async Task<ActionResult<List<TagReportItem>>> GetReport()
    {
        return Ok(await tagsService.GetReportAsync());
    }
}
