using Backend.Modules.Tasks;

namespace Backend.Modules.CustomTable;

public class CustomRow
{
    public int Id { get; set; }
    public int TaskItemId { get; set; }
    public TaskItem? TaskItem { get; set; }
    public int Order { get; set; }
    public string? Color { get; set; }
    public int? ParentRowId { get; set; }
    public CustomRow? ParentRow { get; set; }
    public string? SubTableName { get; set; }
    public DateTime? DeletedAt { get; set; }
}
