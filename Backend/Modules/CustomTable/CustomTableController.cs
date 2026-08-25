using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Modules.CustomTable;

[ApiController]
[Authorize]
[Route("api/tasks/{taskId:int}/table")]
public class CustomTableController(CustomTableService tableService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<CustomTableResponse>> Get(int taskId)
    {
        var result = await tableService.GetForTaskAsync(taskId);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpDelete]
    public async Task<IActionResult> DeleteTable(int taskId)
    {
        var deleted = await tableService.DeleteTableAsync(taskId);
        return deleted ? NoContent() : NotFound();
    }

    [HttpPut("name")]
    public async Task<IActionResult> SetTableName(int taskId, SetTableNameRequest request)
    {
        var success = await tableService.SetTableNameAsync(taskId, request.Name);
        return success ? NoContent() : NotFound();
    }

    [HttpPut("rows/{rowId:int}/subtable/name")]
    public async Task<IActionResult> SetSubTableName(int taskId, int rowId, SetTableNameRequest request)
    {
        var success = await tableService.SetSubTableNameAsync(rowId, request.Name);
        return success ? NoContent() : NotFound();
    }

    [HttpPost("columns")]
    public async Task<ActionResult<ColumnResponse>> AddColumn(int taskId, CreateColumnRequest request)
    {
        var result = await tableService.AddColumnAsync(taskId, request.Name);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpPut("columns/{columnId:int}")]
    public async Task<ActionResult<ColumnResponse>> RenameColumn(int taskId, int columnId, UpdateColumnRequest request)
    {
        var result = await tableService.RenameColumnAsync(columnId, request.Name);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpDelete("columns/{columnId:int}")]
    public async Task<IActionResult> DeleteColumn(int taskId, int columnId)
    {
        var deleted = await tableService.DeleteColumnAsync(columnId);
        return deleted ? NoContent() : NotFound();
    }

    [HttpPost("rows")]
    public async Task<ActionResult<RowResponse>> AddRow(int taskId)
    {
        var result = await tableService.AddRowAsync(taskId);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpDelete("rows/{rowId:int}")]
    public async Task<IActionResult> DeleteRow(int taskId, int rowId)
    {
        var deleted = await tableService.DeleteRowAsync(rowId);
        return deleted ? NoContent() : NotFound();
    }

    [HttpPut("cells/{rowId:int}/{columnId:int}")]
    public async Task<IActionResult> SetCell(int taskId, int rowId, int columnId, SetCellRequest request)
    {
        var success = await tableService.SetCellAsync(rowId, columnId, request.Value);
        return success ? NoContent() : NotFound();
    }

    [HttpPut("cells/{rowId:int}/{columnId:int}/color")]
    public async Task<IActionResult> SetCellColor(int taskId, int rowId, int columnId, SetCellColorRequest request)
    {
        var success = await tableService.SetCellColorAsync(rowId, columnId, request.Color);
        return success ? NoContent() : NotFound();
    }

    [HttpPost("cells/{rowId:int}/{columnId:int}/tags")]
    public async Task<ActionResult<CellDto>> AddCellTag(int taskId, int rowId, int columnId, AddCellTagRequest request)
    {
        var result = await tableService.AddCellTagAsync(rowId, columnId, request.Name);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpDelete("cells/{rowId:int}/{columnId:int}/tags/{tagId:int}")]
    public async Task<ActionResult<CellDto>> RemoveCellTag(int taskId, int rowId, int columnId, int tagId)
    {
        var result = await tableService.RemoveCellTagAsync(rowId, columnId, tagId);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpPut("columns/{columnId:int}/color")]
    public async Task<ActionResult<ColumnResponse>> SetColumnColor(int taskId, int columnId, SetColorRequest request)
    {
        var result = await tableService.SetColumnColorAsync(columnId, request.Color);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpPut("rows/{rowId:int}/color")]
    public async Task<ActionResult<RowResponse>> SetRowColor(int taskId, int rowId, SetColorRequest request)
    {
        var result = await tableService.SetRowColorAsync(rowId, request.Color);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpPut("columns/reorder")]
    public async Task<IActionResult> ReorderColumns(int taskId, ReorderRequest request)
    {
        await tableService.ReorderColumnsAsync(taskId, request.Ids);
        return NoContent();
    }

    [HttpPut("rows/reorder")]
    public async Task<IActionResult> ReorderRows(int taskId, ReorderRequest request)
    {
        await tableService.ReorderRowsAsync(taskId, request.Ids);
        return NoContent();
    }

    [HttpPut]
    public async Task<ActionResult<CustomTableResponse>> Restore(int taskId, RestoreTableRequest request)
    {
        var result = await tableService.RestoreAsync(taskId, request);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpPost("import")]
    public async Task<ActionResult<CustomTableResponse>> Import(int taskId, ImportTableRequest request)
    {
        var result = await tableService.ImportAsync(taskId, request.FileName, new RestoreTableRequest(request.Columns, request.Rows));
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpPost("export-log")]
    public async Task<IActionResult> LogExport(int taskId, ExportLogRequest request)
    {
        var success = await tableService.LogExportAsync(taskId, request.FileName);
        return success ? NoContent() : NotFound();
    }

    [HttpGet("rows/{rowId:int}/subtable")]
    public async Task<ActionResult<CustomTableResponse>> GetSubTable(int taskId, int rowId)
    {
        var result = await tableService.GetSubTableAsync(rowId);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpPost("rows/{rowId:int}/subtable")]
    public async Task<ActionResult<CustomTableResponse>> CreateSubTable(int taskId, int rowId)
    {
        var result = await tableService.CreateSubTableAsync(rowId);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpDelete("rows/{rowId:int}/subtable")]
    public async Task<IActionResult> DeleteSubTable(int taskId, int rowId)
    {
        await tableService.DeleteSubTableAsync(rowId);
        return NoContent();
    }

    [HttpPost("rows/{rowId:int}/subtable/columns")]
    public async Task<ActionResult<ColumnResponse>> AddSubTableColumn(int taskId, int rowId, CreateColumnRequest request)
    {
        var result = await tableService.AddSubTableColumnAsync(rowId, request.Name);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpPost("rows/{rowId:int}/subtable/rows")]
    public async Task<ActionResult<RowResponse>> AddSubTableRow(int taskId, int rowId)
    {
        var result = await tableService.AddSubTableRowAsync(rowId);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpPut("rows/{rowId:int}/subtable")]
    public async Task<ActionResult<CustomTableResponse>> RestoreSubTable(int taskId, int rowId, RestoreTableRequest request)
    {
        var result = await tableService.RestoreSubTableAsync(rowId, request);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }
}
