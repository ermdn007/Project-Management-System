namespace Backend.Modules.Auth;

public class UserPhoneNumber
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public required string Number { get; set; }
}
