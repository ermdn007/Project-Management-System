using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Backend.Common;
using Backend.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace Backend.Modules.Auth;

public class AuthService(AppDbContext db, IConfiguration config)
{
    // B-01: kullanıcıyı yalnızca Admin oluşturur (UsersController) ya da ilk kurulumda
    // EnsureBootstrapAdminAsync; herkese açık kayıt yok. E-posta zaten varsa null döner.
    public async Task<User?> CreateUserAsync(CreateUserRequest request, Role role)
    {
        AccountInputValidator.Validate(request.Email, request.Password, request.FirstName, request.LastName, request.Phone);

        var emailExists = await db.Users.AnyAsync(u => u.Email == request.Email);
        if (emailExists)
        {
            return null;
        }

        var user = new User
        {
            Email = request.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = role,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
        };
        user.PhoneNumbers.Add(new UserPhoneNumber { Number = request.Phone.Trim(), User = user });

        db.Users.Add(user);
        await db.SaveChangesAsync();

        return user;
    }

    // Boş veritabanında ilk Admin'i yapılandırmadan (Bootstrap:AdminEmail / AdminPassword) oluşturur.
    // Kullanıcı varsa ya da ayar eksikse hiçbir şey yapmaz; true yalnızca hesap oluştuğunda döner.
    public async Task<bool> EnsureBootstrapAdminAsync(string? email, string? password)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password) || await db.Users.AnyAsync())
        {
            return false;
        }

        // Ad/soyad/telefon yer tutucudur; Admin profil sayfasından değiştirir.
        var user = await CreateUserAsync(new CreateUserRequest(email, password, "Sistem", "Yöneticisi", "-"), Role.Admin);
        return user is not null;
    }

    public async Task<AuthResponse?> LoginAsync(LoginRequest request)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
        if (user is null || user.AnonymizedAt is not null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            return null;
        }

        return new AuthResponse(GenerateToken(user), user.Id, user.Email, user.Role);
    }

    // B-09: kullanıcı kendi parolasını mevcut parolayı doğrulayarak değiştirir. Yanlış mevcut parola,
    // bilinmeyen ya da anonimleştirilmiş kullanıcı → null; zayıf / eskisiyle aynı yeni parola → ValidationException.
    public async Task<AuthResponse?> ChangePasswordAsync(int userId, string? currentPassword, string? newPassword)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null || user.AnonymizedAt is not null || string.IsNullOrEmpty(currentPassword)
            || !BCrypt.Net.BCrypt.Verify(currentPassword, user.PasswordHash))
        {
            return null;
        }

        AccountInputValidator.ValidatePassword(newPassword);
        if (newPassword == currentPassword)
        {
            throw new ValidationException("account.passwordUnchanged", "The new password cannot be the same as the current password.");
        }

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
        user.TokenVersion++; // B-04: bu ana kadar verilmiş bütün token'lar geçersiz
        await db.SaveChangesAsync();

        // Eski token'lar düştü; parolayı değiştiren kişinin kendi oturumu için taze token verilir.
        return new AuthResponse(GenerateToken(user), user.Id, user.Email, user.Role);
    }

    private string GenerateToken(User user)
    {
        var jwtSection = config.GetSection("Jwt");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSection["Key"]!));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
            new Claim(TokenRevocation.VersionClaim, user.TokenVersion.ToString()),
        };

        var token = new JwtSecurityToken(
            issuer: jwtSection["Issuer"],
            audience: jwtSection["Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddDays(7),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
