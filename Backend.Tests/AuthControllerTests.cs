using Backend.Common;
using Backend.Modules.Auth;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace Backend.Tests;

public class AuthControllerTests
{
    [Fact]
    public async Task Login_UnknownEmailAndWrongPassword_ReturnSameStatusAndCode()
    {
        using var test = new TestDatabase();
        var auth = new AuthService(test.Db, TestConfig.Jwt());
        await auth.CreateUserAsync(
            new CreateUserRequest("user@test.local", "CorrectPassword1!", "First", "User", "5551112233"),
            Role.CalismaYetkisi);
        var controller = new AuthController(auth);

        var unknownEmail = await controller.Login(new LoginRequest("unknown@test.local", "CorrectPassword1!"));
        var wrongPassword = await controller.Login(new LoginRequest("user@test.local", "WrongPassword"));

        var unknownResult = Assert.IsType<UnauthorizedObjectResult>(unknownEmail.Result);
        var wrongResult = Assert.IsType<UnauthorizedObjectResult>(wrongPassword.Result);
        Assert.Equal(401, unknownResult.StatusCode);
        Assert.Equal(401, wrongResult.StatusCode);

        var unknownBody = Assert.IsType<ApiErrorBody>(unknownResult.Value);
        var wrongBody = Assert.IsType<ApiErrorBody>(wrongResult.Value);
        Assert.Equal("auth.invalidCredentials", unknownBody.Code);
        Assert.Equal(unknownBody.Code, wrongBody.Code);
        Assert.Equal(unknownBody.Message, wrongBody.Message);
        Assert.Null(unknownBody.Args);
        Assert.Null(wrongBody.Args);
    }
}
