using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Backend.Modules.Auth;
using Xunit;

namespace Backend.Tests;

// B-04 (docs/guvenlik/BULGULAR.md): token 7 gün geçerliydi; parola değişimi, anonimleştirme
// ve rol düşürme eski token'ı etkilemiyordu. Artık her istekte token'daki sürüm ve rol veritabanıyla karşılaştırılır.
public class TokenRevocationTests
{
    private static ClaimsPrincipal PrincipalFor(User user, Role? roleClaim = null, int? version = null, bool includeVersion = true)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Role, (roleClaim ?? user.Role).ToString()),
        };
        if (includeVersion)
        {
            claims.Add(new Claim(TokenRevocation.VersionClaim, (version ?? user.TokenVersion).ToString()));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
    }

    private static async Task<(TestDatabase test, AuthService auth, User user)> SetupAsync(Role role = Role.CalismaYetkisi)
    {
        var test = new TestDatabase();
        var auth = new AuthService(test.Db, TestConfig.Jwt());
        var user = await auth.CreateUserAsync(new CreateUserRequest("u@test.local", "Password123!", "A", "B", "555"), role);
        return (test, auth, user!);
    }

    [Fact]
    public async Task ValidToken_ReturnsCurrentRole()
    {
        var (test, _, user) = await SetupAsync(Role.TamYetki);
        using var _t = test;

        var role = await TokenRevocation.ValidateAsync(test.Db, PrincipalFor(user));

        Assert.Equal(Role.TamYetki, role);
    }

    [Fact]
    public async Task RoleChangedInDatabase_TakesEffectWithoutNewToken()
    {
        var (test, _, user) = await SetupAsync(Role.TamYetki);
        using var _t = test;
        var oldPrincipal = PrincipalFor(user); // token TamYetki claim'iyle üretilmişti
        user.Role = Role.Ziyaretci;
        await test.Db.SaveChangesAsync();

        var role = await TokenRevocation.ValidateAsync(test.Db, oldPrincipal);

        Assert.Equal(Role.Ziyaretci, role);
    }

    [Fact]
    public async Task PasswordChange_RevokesOldTokens()
    {
        var (test, auth, user) = await SetupAsync();
        using var _t = test;
        var oldPrincipal = PrincipalFor(user);

        await auth.ChangePasswordAsync(user.Id, "Password123!", "NewPassword456");

        Assert.Null(await TokenRevocation.ValidateAsync(test.Db, oldPrincipal));
        var fresh = await auth.LoginAsync(new LoginRequest("u@test.local", "NewPassword456"));
        Assert.NotNull(fresh);
        var freshClaims = new JwtSecurityTokenHandler().ReadJwtToken(fresh!.Token).Claims;
        Assert.Equal("1", freshClaims.Single(c => c.Type == TokenRevocation.VersionClaim).Value);
    }

    [Fact]
    public async Task AnonymizedUser_TokenIsRejected()
    {
        var (test, _, user) = await SetupAsync();
        using var _t = test;
        var principal = PrincipalFor(user);
        user.AnonymizedAt = DateTime.UtcNow;
        await test.Db.SaveChangesAsync();

        Assert.Null(await TokenRevocation.ValidateAsync(test.Db, principal));
    }

    [Fact]
    public async Task UnknownUser_TokenIsRejected()
    {
        using var test = new TestDatabase();
        var ghost = new User { Id = 4242, Email = "ghost@test.local", PasswordHash = "x", Role = Role.Admin };

        Assert.Null(await TokenRevocation.ValidateAsync(test.Db, PrincipalFor(ghost)));
    }

    [Fact]
    public async Task LegacyTokenWithoutVersionClaim_IsAcceptedOnlyWhileVersionIsZero()
    {
        var (test, auth, user) = await SetupAsync();
        using var _t = test;
        var legacy = PrincipalFor(user, includeVersion: false);

        Assert.Equal(Role.CalismaYetkisi, await TokenRevocation.ValidateAsync(test.Db, legacy));

        await auth.ChangePasswordAsync(user.Id, "Password123!", "NewPassword456");

        Assert.Null(await TokenRevocation.ValidateAsync(test.Db, legacy));
    }

    [Fact]
    public async Task NewLoginToken_CarriesTheCurrentVersion()
    {
        var (test, auth, _) = await SetupAsync();
        using var _t = test;

        var login = await auth.LoginAsync(new LoginRequest("u@test.local", "Password123!"));

        var claims = new JwtSecurityTokenHandler().ReadJwtToken(login!.Token).Claims;
        Assert.Equal("0", claims.Single(c => c.Type == TokenRevocation.VersionClaim).Value);
    }
}
