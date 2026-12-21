using Backend.Common;
using Backend.Modules.Auth;
using Xunit;

namespace Backend.Tests;

public class AuthServiceTests
{
    [Fact]
    public async Task Register_FirstUser_BecomesAdmin()
    {
        using var test = new TestDatabase();
        var auth = new AuthService(test.Db, TestConfig.Jwt());

        var response = await auth.RegisterAsync(new RegisterRequest("first@test.local", "Password123!", "First", "User", "5551112233"));

        Assert.NotNull(response);
        Assert.Equal(Role.Admin, response!.Role);
    }

    [Fact]
    public async Task Register_SecondUser_IsNotAdmin()
    {
        using var test = new TestDatabase();
        var auth = new AuthService(test.Db, TestConfig.Jwt());

        await auth.RegisterAsync(new RegisterRequest("first@test.local", "Password123!", "First", "User", "5551112233"));
        var second = await auth.RegisterAsync(new RegisterRequest("second@test.local", "Password123!", "Second", "User", "5551112244"));

        Assert.NotNull(second);
        Assert.Equal(Role.CalismaYetkisi, second!.Role);
    }

    [Fact]
    public async Task Register_DuplicateEmail_ReturnsNull()
    {
        using var test = new TestDatabase();
        var auth = new AuthService(test.Db, TestConfig.Jwt());

        await auth.RegisterAsync(new RegisterRequest("dup@test.local", "Password123!", "First", "User", "5551112233"));
        var second = await auth.RegisterAsync(new RegisterRequest("dup@test.local", "Password123!", "Second", "User", "5551112244"));

        Assert.Null(second);
    }

    [Fact]
    public async Task Login_WrongPassword_ReturnsNull()
    {
        using var test = new TestDatabase();
        var auth = new AuthService(test.Db, TestConfig.Jwt());
        await auth.RegisterAsync(new RegisterRequest("user@test.local", "CorrectPassword1!", "First", "User", "5551112233"));

        var result = await auth.LoginAsync(new LoginRequest("user@test.local", "WrongPassword"));

        Assert.Null(result);
    }

    [Fact]
    public async Task Login_CorrectPassword_ReturnsToken()
    {
        using var test = new TestDatabase();
        var auth = new AuthService(test.Db, TestConfig.Jwt());
        await auth.RegisterAsync(new RegisterRequest("user@test.local", "CorrectPassword1!", "First", "User", "5551112233"));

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
        var registered = await auth.RegisterAsync(new RegisterRequest("erased@test.local", "CorrectPassword1!", "First", "User", "5551112233"));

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
    public async Task Register_ShortPassword_Throws(string password)
    {
        using var test = new TestDatabase();
        var auth = new AuthService(test.Db, TestConfig.Jwt());

        await Assert.ThrowsAsync<ValidationException>(() =>
            auth.RegisterAsync(new RegisterRequest("a@test.local", password, "First", "User", "5551112233")));
        Assert.False(test.Db.Users.Any());
    }

    [Fact]
    public async Task Register_PasswordOver72Bytes_Throws()
    {
        using var test = new TestDatabase();
        var auth = new AuthService(test.Db, TestConfig.Jwt());

        // BCrypt yalnızca ilk 72 baytı kullanır; fazlası sessizce yok sayılırdı.
        await Assert.ThrowsAsync<ValidationException>(() =>
            auth.RegisterAsync(new RegisterRequest("a@test.local", new string('x', 73), "First", "User", "5551112233")));
    }

    [Theory]
    [InlineData("notanemail")]
    [InlineData("a@b")]
    [InlineData("a b@test.local")]
    [InlineData("")]
    public async Task Register_InvalidEmail_Throws(string email)
    {
        using var test = new TestDatabase();
        var auth = new AuthService(test.Db, TestConfig.Jwt());

        await Assert.ThrowsAsync<ValidationException>(() =>
            auth.RegisterAsync(new RegisterRequest(email, "Password123!", "First", "User", "5551112233")));
    }

    [Theory]
    [InlineData(" ", "User", "5551112233")]
    [InlineData("First", "", "5551112233")]
    [InlineData("First", "User", "  ")]
    public async Task Register_BlankNameOrPhone_Throws(string first, string last, string phone)
    {
        using var test = new TestDatabase();
        var auth = new AuthService(test.Db, TestConfig.Jwt());

        await Assert.ThrowsAsync<ValidationException>(() =>
            auth.RegisterAsync(new RegisterRequest("a@test.local", "Password123!", first, last, phone)));
    }

    [Fact]
    public async Task Register_ValidInput_StillSucceeds()
    {
        using var test = new TestDatabase();
        var auth = new AuthService(test.Db, TestConfig.Jwt());

        var response = await auth.RegisterAsync(new RegisterRequest("Valid.Name@test.local", "Password123!", "First", "User", "5551112233"));

        Assert.NotNull(response);
    }
}
