using Microsoft.AspNetCore.Mvc;

namespace Backend.Modules.Auth;

[ApiController]
[Route("api/auth")]
public class AuthController(AuthService authService) : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request)
    {
        var result = await authService.RegisterAsync(request);
        if (result is null)
        {
            return Conflict(new { message = "Bu e-posta adresi zaten kayıtlı." });
        }

        return Ok(result);
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        var result = await authService.LoginAsync(request);
        if (result is null)
        {
            return Unauthorized(new { message = "E-posta veya şifre hatalı." });
        }

        return Ok(result);
    }
}
