namespace Backend.Modules.Auth;

public record CreateUserRequest(string Email, string Password, string FirstName, string LastName, string Phone);

public record LoginRequest(string Email, string Password);

public record AuthResponse(string Token, int Id, string Email, Role Role);
