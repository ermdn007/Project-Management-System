using Backend.Modules.Auth;
using Backend.Modules.CustomTable;

namespace Backend.Modules.Tags;

public class Tag
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public string? Color { get; set; }
    public int CreatedByUserId { get; set; }
    public User? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<CustomCell> Cells { get; set; } = [];
}
