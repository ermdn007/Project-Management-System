namespace Backend.Modules.Auth;

public class UserContactEmail
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public required string Email { get; set; }
}
