using Backend.Common;
using Backend.Modules.Auth;
using Xunit;

namespace Backend.Tests;

public class AuthServiceTests
{
    // B-01 (docs/guvenlik/BULGULAR.md): herkese açık kayıt ve "ilk kayıt Admin olur" kuralı
    // kalktı; hesabı Admin açar, ilk Admin yapılandırmadan gelir.
    [Fact]
    public async Task CreateUser_UsesTheGivenRole_NeverAdminByDefault()
    {
        using var test = new TestDatabase();
        var auth = new AuthService(test.Db, TestConfig.Jwt());

        var first = await auth.CreateUserAsync(new CreateUserRequest("first@test.local", "Password123!", "First", "User", "5551112233"), Role.CalismaYetkisi);
        var second = await auth.CreateUserAsync(new CreateUserRequest("second@test.local", "Password123!", "Second", "User", "5551112244"), Role.Ziyaretci);

        Assert.Equal(Role.CalismaYetkisi, first!.Role);
        Assert.Equal(Role.Ziyaretci, second!.Role);
    }

    [Fact]
    public async Task CreateUser_StoresHashedPasswordAndPhone()
    {
        using var test = new TestDatabase();
        var auth = new AuthService(test.Db, TestConfig.Jwt());

        var user = await auth.CreateUserAsync(new CreateUserRequest("a@test.local", "Password123!", " Ada ", "User", " 5551112233 "), Role.CalismaYetkisi);

        var stored = test.Db.Users.Single(u => u.Id == user!.Id);
        Assert.NotEqual("Password123!", stored.PasswordHash);
        Assert.True(BCrypt.Net.BCrypt.Verify("Password123!", stored.PasswordHash));
        Assert.Equal("Ada", stored.FirstName);
        Assert.Equal("5551112233", test.Db.Set<UserPhoneNumber>().Single(n => n.UserId == stored.Id).Number);
    }

    [Fact]
    public async Task EnsureBootstrapAdmin_EmptyDatabase_CreatesAdminThatCanLogIn()
    {
        using var test = new TestDatabase();
        var auth = new AuthService(test.Db, TestConfig.Jwt());

        var created = await auth.EnsureBootstrapAdminAsync("root@test.local", "Password123!");

        Assert.True(created);
        var login = await auth.LoginAsync(new LoginRequest("root@test.local", "Password123!"));
        Assert.Equal(Role.Admin, login!.Role);
    }

    [Fact]
    public async Task EnsureBootstrapAdmin_WhenUsersExist_DoesNothing()
    {
        using var test = new TestDatabase();
        var auth = new AuthService(test.Db, TestConfig.Jwt());
        await auth.CreateUserAsync(new CreateUserRequest("first@test.local", "Password123!", "First", "User", "5551112233"), Role.CalismaYetkisi);

        var created = await auth.EnsureBootstrapAdminAsync("root@test.local", "Password123!");

        Assert.False(created);
        Assert.Equal(1, test.Db.Users.Count());
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("root@test.local", null)]
    [InlineData("", "Password123!")]
    public async Task EnsureBootstrapAdmin_WithoutConfig_DoesNothing(string? email, string? password)
    {
        using var test = new TestDatabase();
        var auth = new AuthService(test.Db, TestConfig.Jwt());

        var created = await auth.EnsureBootstrapAdminAsync(email, password);

        Assert.False(created);
        Assert.False(test.Db.Users.Any());
    }

    [Fact]
    public async Task EnsureBootstrapAdmin_WeakPassword_Throws()
    {
        using var test = new TestDatabase();
        var auth = new AuthService(test.Db, TestConfig.Jwt());

        await Assert.ThrowsAsync<ValidationException>(() => auth.EnsureBootstrapAdminAsync("root@test.local", "short"));
        Assert.False(test.Db.Users.Any());
    }

    [Fact]
    public async Task CreateUser_DuplicateEmail_ReturnsNull()
    {
        using var test = new TestDatabase();
        var auth = new AuthService(test.Db, TestConfig.Jwt());

        await auth.CreateUserAsync(new CreateUserRequest("dup@test.local", "Password123!", "First", "User", "5551112233"), Role.CalismaYetkisi);
        var second = await auth.CreateUserAsync(new CreateUserRequest("dup@test.local", "Password123!", "Second", "User", "5551112244"), Role.CalismaYetkisi);

        Assert.Null(second);
    }

    [Fact]
    public async Task Login_WrongPassword_ReturnsNull()
    {
        using var test = new TestDatabase();
        var auth = new AuthService(test.Db, TestConfig.Jwt());
        await auth.CreateUserAsync(new CreateUserRequest("user@test.local", "CorrectPassword1!", "First", "User", "5551112233"), Role.CalismaYetkisi);

        var result = await auth.LoginAsync(new LoginRequest("user@test.local", "WrongPassword"));

        Assert.Null(result);
    }

    [Fact]
    public async Task Login_CorrectPassword_ReturnsToken()
    {
        using var test = new TestDatabase();
        var auth = new AuthService(test.Db, TestConfig.Jwt());
        await auth.CreateUserAsync(new CreateUserRequest("user@test.local", "CorrectPassword1!", "First", "User", "5551112233"), Role.CalismaYetkisi);

        var result = await auth.LoginAsync(new LoginRequest("user@test.local", "CorrectPassword1!"));

        Assert.NotNull(result);
        Assert.False(string.IsNullOrEmpty(result!.Token));
    }

    // The KVKK erasure endpoint sets AnonymizedAt and blocks login as a second line of
    // defense beyond just wiping the credentials — this locks that in as a regression test.
    [Fact]
    public async Task Login_AnonymizedUser_IsBlockedEvenWithMatchingCredentials()
    {
        using var test = new TestDatabase();
        var auth = new AuthService(test.Db, TestConfig.Jwt());
        var registered = await auth.CreateUserAsync(new CreateUserRequest("erased@test.local", "CorrectPassword1!", "First", "User", "5551112233"), Role.CalismaYetkisi);

        var user = await test.Db.Users.FindAsync(registered!.Id);
        user!.AnonymizedAt = DateTime.UtcNow;
        await test.Db.SaveChangesAsync();

        var result = await auth.LoginAsync(new LoginRequest("erased@test.local", "CorrectPassword1!"));

        Assert.Null(result);
    }

    // B-02 (docs/guvenlik/BULGULAR.md): kayıt girdisi doğrulanmıyordu; "1" parolası,
    // "notanemail" e-postası ve boş ad kabul ediliyordu.
    [Theory]
    [InlineData("1")]
    [InlineData("short123")]
    public async Task CreateUser_ShortPassword_Throws(string password)
    {
        using var test = new TestDatabase();
        var auth = new AuthService(test.Db, TestConfig.Jwt());

        await Assert.ThrowsAsync<ValidationException>(() =>
            auth.CreateUserAsync(new CreateUserRequest("a@test.local", password, "First", "User", "5551112233"), Role.CalismaYetkisi));
        Assert.False(test.Db.Users.Any());
    }

    [Fact]
    public async Task CreateUser_PasswordOver72Bytes_Throws()
    {
        using var test = new TestDatabase();
        var auth = new AuthService(test.Db, TestConfig.Jwt());

        // BCrypt yalnızca ilk 72 baytı kullanır; fazlası sessizce yok sayılırdı.
        await Assert.ThrowsAsync<ValidationException>(() =>
            auth.CreateUserAsync(new CreateUserRequest("a@test.local", new string('x', 73), "First", "User", "5551112233"), Role.CalismaYetkisi));
    }

    [Theory]
    [InlineData("notanemail")]
    [InlineData("a@b")]
    [InlineData("a b@test.local")]
    [InlineData("")]
    public async Task CreateUser_InvalidEmail_Throws(string email)
    {
        using var test = new TestDatabase();
        var auth = new AuthService(test.Db, TestConfig.Jwt());

        await Assert.ThrowsAsync<ValidationException>(() =>
            auth.CreateUserAsync(new CreateUserRequest(email, "Password123!", "First", "User", "5551112233"), Role.CalismaYetkisi));
    }

    [Theory]
    [InlineData(" ", "User", "5551112233")]
    [InlineData("First", "", "5551112233")]
    [InlineData("First", "User", "  ")]
    public async Task CreateUser_BlankNameOrPhone_Throws(string first, string last, string phone)
    {
        using var test = new TestDatabase();
        var auth = new AuthService(test.Db, TestConfig.Jwt());

        await Assert.ThrowsAsync<ValidationException>(() =>
            auth.CreateUserAsync(new CreateUserRequest("a@test.local", "Password123!", first, last, phone), Role.CalismaYetkisi));
    }

    [Fact]
    public async Task CreateUser_ValidInput_StillSucceeds()
    {
        using var test = new TestDatabase();
        var auth = new AuthService(test.Db, TestConfig.Jwt());

        var response = await auth.CreateUserAsync(new CreateUserRequest("Valid.Name@test.local", "Password123!", "First", "User", "5551112233"), Role.CalismaYetkisi);

        Assert.NotNull(response);
    }

    // B-09 (docs/guvenlik/BULGULAR.md): kullanıcı parolasını değiştiremiyordu; Admin'in ilettiği
    // ilk parola kalıcı kalıyordu.
    [Fact]
    public async Task ChangePassword_CorrectCurrent_ReplacesPassword()
    {
        using var test = new TestDatabase();
        var auth = new AuthService(test.Db, TestConfig.Jwt());
        var user = await auth.CreateUserAsync(new CreateUserRequest("u@test.local", "OldPassword123", "A", "B", "555"), Role.CalismaYetkisi);

        var changed = await auth.ChangePasswordAsync(user!.Id, "OldPassword123", "NewPassword456");

        // Parolayı değiştiren kişinin kendi oturumu düşmesin diye taze token döner (B-04).
        Assert.NotNull(changed);
        Assert.False(string.IsNullOrEmpty(changed!.Token));
        Assert.NotNull(await auth.LoginAsync(new LoginRequest("u@test.local", "NewPassword456")));
        Assert.Null(await auth.LoginAsync(new LoginRequest("u@test.local", "OldPassword123")));
    }

    [Fact]
    public async Task ChangePassword_WrongCurrent_ReturnsFalseAndKeepsPassword()
    {
        using var test = new TestDatabase();
        var auth = new AuthService(test.Db, TestConfig.Jwt());
        var user = await auth.CreateUserAsync(new CreateUserRequest("u@test.local", "OldPassword123", "A", "B", "555"), Role.CalismaYetkisi);

        var changed = await auth.ChangePasswordAsync(user!.Id, "WrongPassword999", "NewPassword456");

        Assert.Null(changed);
        Assert.NotNull(await auth.LoginAsync(new LoginRequest("u@test.local", "OldPassword123")));
    }

    [Theory]
    [InlineData("short")]
    [InlineData("OldPassword123")]
    public async Task ChangePassword_WeakOrUnchangedNewPassword_Throws(string newPassword)
    {
        using var test = new TestDatabase();
        var auth = new AuthService(test.Db, TestConfig.Jwt());
        var user = await auth.CreateUserAsync(new CreateUserRequest("u@test.local", "OldPassword123", "A", "B", "555"), Role.CalismaYetkisi);

        await Assert.ThrowsAsync<ValidationException>(() => auth.ChangePasswordAsync(user!.Id, "OldPassword123", newPassword));
        Assert.NotNull(await auth.LoginAsync(new LoginRequest("u@test.local", "OldPassword123")));
    }

    [Fact]
    public async Task ChangePassword_UnknownOrAnonymizedUser_ReturnsFalse()
    {
        using var test = new TestDatabase();
        var auth = new AuthService(test.Db, TestConfig.Jwt());
        var user = await auth.CreateUserAsync(new CreateUserRequest("u@test.local", "OldPassword123", "A", "B", "555"), Role.CalismaYetkisi);
        (await test.Db.Users.FindAsync(user!.Id))!.AnonymizedAt = DateTime.UtcNow;
        await test.Db.SaveChangesAsync();

        Assert.Null(await auth.ChangePasswordAsync(user.Id, "OldPassword123", "NewPassword456"));
        Assert.Null(await auth.ChangePasswordAsync(424242, "OldPassword123", "NewPassword456"));
    }
}
