using Backend.Modules.Tags;

namespace Backend.Modules.CustomTable;

public class CustomCell
{
    public int Id { get; set; }
    public int RowId { get; set; }
    public CustomRow? Row { get; set; }
    public int ColumnId { get; set; }
    public CustomColumn? Column { get; set; }
    public string? Value { get; set; }
    public string? Color { get; set; }
    public List<Tag> Tags { get; set; } = [];
}
