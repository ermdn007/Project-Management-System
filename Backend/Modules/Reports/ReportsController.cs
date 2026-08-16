using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Modules.Reports;

[ApiController]
[Authorize]
[Route("api")]
public class ReportsController(ReportsService reportsService) : ControllerBase
{
    [HttpPost("tasks/{taskId:int}/reports")]
    public async Task<ActionResult<TaskReportDetailDto>> Generate(int taskId)
    {
        var result = await reportsService.GenerateAsync(taskId);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpGet("reports")]
    public async Task<ActionResult<List<TaskReportSummaryDto>>> GetHistory()
    {
        return Ok(await reportsService.GetHistoryAsync());
    }

    [HttpGet("reports/{id:int}")]
    public async Task<ActionResult<TaskReportDetailDto>> GetById(int id)
    {
        var result = await reportsService.GetByIdAsync(id);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }
}
