using Backend.Modules.ActivityLog;
using Backend.Modules.Auth;
using Backend.Modules.Notifications;
using Backend.Modules.Users;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace Backend.Tests;

public class UsersControllerTests
{
    // A deliberately unlikely id: auto-generated test users start at 1, and this must never
    // collide with one unless a test explicitly seeds an acting-admin row (see the self-target test).
    private static (TestDatabase test, UsersController controller, FakeCurrentUserService currentUser) Setup(int adminId = 9999)
    {
        var test = new TestDatabase();
        // ActivityLog.UserId is a required (Restrict) FK, so every action logged by the
        // acting admin needs a real row behind it, not just a claim in FakeCurrentUserService.
        test.Db.Users.Add(new User { Id = adminId, Email = $"admin{adminId}@test.local", PasswordHash = "hash", Role = Role.Admin });
        test.Db.SaveChanges();

        var currentUser = new FakeCurrentUserService { UserId = adminId, Role = Role.Admin };
        var controller = new UsersController(test.Db, currentUser, new NotificationService(test.Db), new ActivityLogService(test.Db), new AuthService(test.Db, TestConfig.Jwt()));
        return (test, controller, currentUser);
    }

    private static async Task<User> AddUserAsync(TestDatabase test, Role role = Role.CalismaYetkisi, string email = "user@test.local")
    {
        var user = new User { Email = email, PasswordHash = "hash", Role = role, FirstName = "Ad", LastName = "Soyad" };
        test.Db.Users.Add(user);
        await test.Db.SaveChangesAsync();
        return user;
    }

    [Fact]
    public async Task SetPermissions_CannotChangeAdminsRole()
    {
        var (test, controller, _) = Setup();
        var admin = await AddUserAsync(test, Role.Admin, "admin2@test.local");

        var result = await controller.SetPermissions(admin.Id, new SetUserPermissionRequest(Role.CalismaYetkisi));

        Assert.IsType<BadRequestObjectResult>(result.Result);
    }

    [Fact]
    public async Task SetPermissions_CannotPromoteToAdmin()
    {
        var (test, controller, _) = Setup();
        var user = await AddUserAsync(test);

        var result = await controller.SetPermissions(user.Id, new SetUserPermissionRequest(Role.Admin));

        Assert.IsType<BadRequestObjectResult>(result.Result);
    }

    [Fact]
    public async Task AnonymizeUser_CannotTargetSelf()
    {
        var (test, controller, currentUser) = Setup(adminId: 1);

        var result = await controller.AnonymizeUser(currentUser.UserId);

        Assert.IsType<BadRequestObjectResult>(result.Result);
    }

    [Fact]
    public async Task AnonymizeUser_CannotTargetAdmin()
    {
        var (test, controller, _) = Setup();
        var targetAdmin = await AddUserAsync(test, Role.Admin, "otheradmin@test.local");

        var result = await controller.AnonymizeUser(targetAdmin.Id);

        Assert.IsType<BadRequestObjectResult>(result.Result);
    }

    [Fact]
    public async Task AnonymizeUser_ScrubsPersonalDataAndPreventsFutureLogin()
    {
        var (test, controller, _) = Setup();
        var user = await AddUserAsync(test, Role.CalismaYetkisi, "toerase@test.local");
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword("SomePassword1!");
        test.Db.UserPhoneNumbers.Add(new UserPhoneNumber { UserId = user.Id, Number = "5551234567" });
        await test.Db.SaveChangesAsync();

        var result = await controller.AnonymizeUser(user.Id);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<UserPermissionResponse>(ok.Value);
        Assert.Null(response.FirstName);
        Assert.Null(response.LastName);
        Assert.NotNull(response.AnonymizedAt);
        Assert.DoesNotContain("toerase@test.local", response.Email);

        var auth = new AuthService(test.Db, TestConfig.Jwt());
        var loginResult = await auth.LoginAsync(new LoginRequest("toerase@test.local", "SomePassword1!"));
        Assert.Null(loginResult);

        Assert.Empty(test.Db.UserPhoneNumbers);
    }

    [Fact]
    public async Task AnonymizeUser_AlreadyAnonymized_ReturnsBadRequest()
    {
        var (test, controller, _) = Setup();
        var user = await AddUserAsync(test);

        await controller.AnonymizeUser(user.Id);
        var secondAttempt = await controller.AnonymizeUser(user.Id);

        Assert.IsType<BadRequestObjectResult>(secondAttempt.Result);
    }

    [Fact]
    public async Task GetUsers_ExcludesAnonymizedAccounts()
    {
        var (test, controller, _) = Setup();
        var active = await AddUserAsync(test, email: "active@test.local");
        var erased = await AddUserAsync(test, email: "erased@test.local");
        await controller.AnonymizeUser(erased.Id);

        var result = await controller.GetUsers();

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var summaries = Assert.IsType<List<UserSummary>>(ok.Value);
        Assert.Contains(summaries, u => u.Id == active.Id);
        Assert.DoesNotContain(summaries, u => u.Id == erased.Id);
    }

    // B-01: hesabı Admin açar ve teslim eder; herkese açık kayıt ucu yok.
    [Fact]
    public async Task CreateUser_AsAdmin_CreatesAccountWithRequestedRole()
    {
        var (test, controller, _) = Setup();

        var result = await controller.CreateUser(new CreateUserApiRequest("new@test.local", "Password123!", "Yeni", "Kisi", "5551112233", Role.TamYetki));

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var created = Assert.IsType<UserPermissionResponse>(ok.Value);
        Assert.Equal(Role.TamYetki, created.Role);
        Assert.Contains(test.Db.Users, u => u.Email == "new@test.local");
        Assert.Contains(test.Db.ActivityLogs, l => l.UserId == 9999 && l.Category == ActivityCategory.Create);
    }

    [Fact]
    public async Task CreateUser_DefaultsToWorkAccessRole()
    {
        var (test, controller, _) = Setup();

        await controller.CreateUser(new CreateUserApiRequest("new@test.local", "Password123!", "Yeni", "Kisi", "5551112233", null));

        Assert.Equal(Role.CalismaYetkisi, test.Db.Users.Single(u => u.Email == "new@test.local").Role);
    }

    [Fact]
    public async Task CreateUser_CannotCreateAnotherAdmin()
    {
        var (test, controller, _) = Setup();

        var result = await controller.CreateUser(new CreateUserApiRequest("new@test.local", "Password123!", "Yeni", "Kisi", "5551112233", Role.Admin));

        Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.DoesNotContain(test.Db.Users, u => u.Email == "new@test.local");
    }

    [Fact]
    public async Task CreateUser_DuplicateEmail_ReturnsConflict()
    {
        var (test, controller, _) = Setup();
        await AddUserAsync(test, email: "dup@test.local");

        var result = await controller.CreateUser(new CreateUserApiRequest("dup@test.local", "Password123!", "Yeni", "Kisi", "5551112233", null));

        Assert.IsType<ConflictObjectResult>(result.Result);
    }

    [Fact]
    public async Task ChangeMyPassword_WrongCurrent_ReturnsBadRequest()
    {
        var (test, controller, currentUser) = Setup();
        var auth = new AuthService(test.Db, TestConfig.Jwt());
        var user = await auth.CreateUserAsync(new CreateUserRequest("me@test.local", "OldPassword123", "A", "B", "555"), Role.CalismaYetkisi);
        currentUser.UserId = user!.Id;

        var result = await controller.ChangeMyPassword(new ChangePasswordRequest("WrongPassword999", "NewPassword456"));

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task ChangeMyPassword_CorrectCurrent_ReturnsFreshToken()
    {
        var (test, controller, currentUser) = Setup();
        var auth = new AuthService(test.Db, TestConfig.Jwt());
        var user = await auth.CreateUserAsync(new CreateUserRequest("me@test.local", "OldPassword123", "A", "B", "555"), Role.CalismaYetkisi);
        currentUser.UserId = user!.Id;

        var result = await controller.ChangeMyPassword(new ChangePasswordRequest("OldPassword123", "NewPassword456"));

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.False(string.IsNullOrEmpty(Assert.IsType<AuthResponse>(ok.Value).Token));
        Assert.Contains(test.Db.ActivityLogs, l => l.UserId == user.Id && l.Message.Contains("parola"));
    }
}
