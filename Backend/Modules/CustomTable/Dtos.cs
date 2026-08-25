using Backend.Modules.Tags;

namespace Backend.Modules.CustomTable;

public record ColumnResponse(int Id, string Name, int Order, string? Color);

public record CellDto(string? Value, string? Color, List<TagDto> Tags);

public record RowResponse(int Id, Dictionary<int, CellDto> Cells, string? Color, bool HasSubTable);

public record CustomTableResponse(string? Name, List<ColumnResponse> Columns, List<RowResponse> Rows);

public record SetTableNameRequest(string? Name);

public record CreateColumnRequest(string Name);

public record UpdateColumnRequest(string Name);

public record SetCellRequest(string? Value);

public record SetCellColorRequest(string? Color);

public record AddCellTagRequest(string Name);

public record ReorderRequest(List<int> Ids);

public record SetColorRequest(string? Color);

public record RestoreColumnDto(string Name, string? Color);

public record RestoreCellDto(string? Value, string? Color, List<string>? TagNames);

public record RestoreRowDto(int? Id, List<RestoreCellDto> Cells, string? Color);

public record RestoreTableRequest(List<RestoreColumnDto> Columns, List<RestoreRowDto> Rows);

public record ImportTableRequest(string? FileName, List<RestoreColumnDto> Columns, List<RestoreRowDto> Rows);

public record ExportLogRequest(string? FileName);
