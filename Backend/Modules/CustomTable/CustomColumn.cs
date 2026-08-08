using Backend.Modules.Tasks;

namespace Backend.Modules.CustomTable;

public class CustomColumn
{
    public int Id { get; set; }
    public int TaskItemId { get; set; }
    public TaskItem? TaskItem { get; set; }
    public required string Name { get; set; }
    public int Order { get; set; }
    public string? Color { get; set; }
    public int? ParentRowId { get; set; }
    public CustomRow? ParentRow { get; set; }
    public DateTime? DeletedAt { get; set; }
}
