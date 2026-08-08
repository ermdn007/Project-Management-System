namespace Backend.Modules.Tasks;

public class Status
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public int Order { get; set; }
    public string? Color { get; set; }
}
