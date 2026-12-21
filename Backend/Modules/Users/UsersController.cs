using Backend.Common;
using Backend.Data;
using Backend.Modules.ActivityLog;
using Backend.Modules.Auth;
using Backend.Modules.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.Users;

[ApiController]
[Authorize]
[Route("api/users")]
public class UsersController(
    AppDbContext db,
    ICurrentUserService currentUser,
    NotificationService notificationService,
    ActivityLogService activityLog,
    AuthService authService
) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<UserSummary>>> GetUsers()
    {
        // Anonymized accounts stay out of assignment/picker lists going forward — their
        // existing assignments and authored records are untouched, just not addable to new work.
        var users = await db.Users
            .Where(u => u.AnonymizedAt == null)
            .OrderBy(u => u.Email)
            .Select(u => new UserSummary(u.Id, u.Email, u.FirstName, u.LastName, u.Role))
            .ToListAsync();

        return Ok(users);
    }

    // B-01: herkese açık kayıt yok; kurumda hesabı Admin açar, e-posta + ilk parolayı kişiye teslim eder.
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<UserPermissionResponse>> CreateUser(CreateUserApiRequest request)
    {
        var role = request.Role ?? Role.CalismaYetkisi;
        if (role == Role.Admin)
        {
            return BadRequest(ApiErrorBody.Create("user.cannotCreateAdmin", "Admin accounts cannot be created from this screen."));
        }

        var user = await authService.CreateUserAsync(
            new CreateUserRequest(request.Email, request.Password, request.FirstName, request.LastName, request.Phone),
            role);
        if (user is null)
        {
            return Conflict(ApiErrorBody.Create("account.emailTaken", "This email address is already registered."));
        }

        activityLog.Log(currentUser.UserId, $"{user.Email} için yeni kullanıcı hesabı oluşturdu.", ActivityCategory.Create);
        await db.SaveChangesAsync();

        return Ok(ToPermissionResponse(user));
    }

    [HttpGet("permissions")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<List<UserPermissionResponse>>> GetPermissions()
    {
        var users = await db.Users.OrderBy(u => u.Email).ToListAsync();
        return Ok(users.Select(ToPermissionResponse));
    }

    [HttpPatch("{id:int}/permissions")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<UserPermissionResponse>> SetPermissions(int id, SetUserPermissionRequest request)
    {
        var user = await db.Users.FindAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        if (user.Role == Role.Admin)
        {
            return BadRequest(ApiErrorBody.Create("user.adminRoleLocked", "The role of an Admin user cannot be changed."));
        }

        if (request.Role == Role.Admin)
        {
            return BadRequest(ApiErrorBody.Create("user.cannotMakeAdmin", "A user cannot be made Admin from this screen."));
        }

        var changed = user.Role != request.Role;
        user.Role = request.Role;
        // A manual, permanent role change overrides whatever temporary assignment was
        // pending — otherwise TemporaryPermissionService would later revert to a stale role.
        user.PreviousRole = null;
        user.TemporaryRoleExpiresAt = null;

        if (changed)
        {
            notificationService.Notify(
                user.Id,
                $"Yetki seviyeniz \"{RoleDisplay.Name(request.Role)}\" olarak güncellendi.",
                NotificationCategory.Permission
            );
        }

        await db.SaveChangesAsync();

        return Ok(ToPermissionResponse(user));
    }

    [HttpPost("{id:int}/temporary-permission")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<UserPermissionResponse>> SetTemporaryPermission(int id, SetTemporaryPermissionRequest request)
    {
        var user = await db.Users.FindAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        if (user.Role == Role.Admin)
        {
            return BadRequest(ApiErrorBody.Create("user.adminRoleLocked", "The role of an Admin user cannot be changed."));
        }

        if (request.Role == Role.Admin)
        {
            return BadRequest(ApiErrorBody.Create("user.cannotMakeAdmin", "A user cannot be made Admin from this screen."));
        }

        if (request.ExpiresAt <= DateTime.UtcNow)
        {
            return BadRequest(ApiErrorBody.Create("user.grantEndMustBeFuture", "The end time must be in the future."));
        }

        // Keep the very first permanent role as the revert target — re-granting a
        // temporary role while one is already active must not overwrite it with the
        // current (already temporary) role.
        user.PreviousRole ??= user.Role;
        user.Role = request.Role;
        user.TemporaryRoleExpiresAt = request.ExpiresAt;

        notificationService.Notify(
            user.Id,
            $"Yetki seviyeniz geçici olarak \"{RoleDisplay.Name(request.Role)}\" yapıldı, {request.ExpiresAt:dd.MM.yyyy HH:mm} (UTC) tarihine kadar geçerli.",
            NotificationCategory.Permission
        );

        await db.SaveChangesAsync();

        return Ok(ToPermissionResponse(user));
    }

    [HttpDelete("{id:int}/temporary-permission")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<UserPermissionResponse>> CancelTemporaryPermission(int id)
    {
        var user = await db.Users.FindAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        if (user.PreviousRole is null)
        {
            return BadRequest(ApiErrorBody.Create("user.noActiveGrant", "This user has no active temporary permission."));
        }

        var revertedRole = user.PreviousRole.Value;
        user.Role = revertedRole;
        user.PreviousRole = null;
        user.TemporaryRoleExpiresAt = null;

        notificationService.Notify(user.Id, $"Geçici yetkiniz sona erdirildi, rolünüz \"{RoleDisplay.Name(revertedRole)}\" olarak geri alındı.", NotificationCategory.Cancel);

        await db.SaveChangesAsync();

        return Ok(ToPermissionResponse(user));
    }

    [HttpGet("{id:int}/export")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<UserDataExportResponse>> ExportUserData(int id)
    {
        var user = await db.Users
            .Include(u => u.PhoneNumbers)
            .Include(u => u.ContactEmails)
            .FirstOrDefaultAsync(u => u.Id == id);

        if (user is null)
        {
            return NotFound();
        }

        var activity = await db.ActivityLogs
            .Where(a => a.UserId == id)
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => new UserExportActivityEntry(a.Message, a.Category.ToString(), a.CreatedAt))
            .ToListAsync();

        return Ok(new UserDataExportResponse(
            user.Id,
            user.Email,
            user.FirstName,
            user.LastName,
            user.Role,
            user.CreatedAt,
            user.PhoneNumbers.Select(p => p.Number).ToList(),
            user.ContactEmails.Select(e => e.Email).ToList(),
            activity
        ));
    }

    // KVKK "unutulma hakkı" (right to erasure): the row is kept — nearly every table
    // (tasks, notes, activity log...) has a Restrict FK to User, so it can't be hard-deleted
    // without breaking referential integrity — but every personally-identifying field is
    // scrubbed and login is permanently blocked (see AuthService.LoginAsync).
    [HttpPost("{id:int}/anonymize")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<UserPermissionResponse>> AnonymizeUser(int id)
    {
        var user = await db.Users
            .Include(u => u.PhoneNumbers)
            .Include(u => u.ContactEmails)
            .FirstOrDefaultAsync(u => u.Id == id);

        if (user is null)
        {
            return NotFound();
        }

        if (user.Id == currentUser.UserId)
        {
            return BadRequest(ApiErrorBody.Create("user.cannotDeleteOwnData", "You cannot delete your own account's data from this screen."));
        }

        if (user.Role == Role.Admin)
        {
            return BadRequest(ApiErrorBody.Create("user.cannotDeleteAdminData", "An Admin user's data cannot be deleted."));
        }

        if (user.AnonymizedAt is not null)
        {
            return BadRequest(ApiErrorBody.Create("user.dataAlreadyDeleted", "This user's data has already been deleted."));
        }

        var erasedName = displayNameFor(user);

        db.UserPhoneNumbers.RemoveRange(user.PhoneNumbers);
        db.UserContactEmails.RemoveRange(user.ContactEmails);
        user.FirstName = null;
        user.LastName = null;
        user.Email = $"silinmis-kullanici-{user.Id}@anonim.local";
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString());
        user.AnonymizedAt = DateTime.UtcNow;

        activityLog.Log(currentUser.UserId, $"'{erasedName}' adlı kullanıcının kişisel verileri KVKK kapsamında silindi.", ActivityCategory.Delete);

        await db.SaveChangesAsync();

        return Ok(ToPermissionResponse(user));

        static string displayNameFor(User u)
        {
            var fullName = $"{u.FirstName} {u.LastName}".Trim();
            return string.IsNullOrWhiteSpace(fullName) ? u.Email : fullName;
        }
    }

    private static UserPermissionResponse ToPermissionResponse(User user) =>
        new(user.Id, user.Email, user.FirstName, user.LastName, user.Role, user.PreviousRole, user.TemporaryRoleExpiresAt, user.AnonymizedAt);

    [HttpGet("me")]
    public async Task<ActionResult<UserProfileResponse>> GetMe()
    {
        var user = await db.Users
            .Include(u => u.PhoneNumbers)
            .Include(u => u.ContactEmails)
            .FirstOrDefaultAsync(u => u.Id == currentUser.UserId);

        if (user is null)
        {
            return NotFound();
        }

        return Ok(ToProfileResponse(user));
    }

    [HttpPut("me")]
    public async Task<ActionResult<UserProfileResponse>> UpdateMe(UpdateProfileRequest request)
    {
        var user = await db.Users
            .Include(u => u.PhoneNumbers)
            .Include(u => u.ContactEmails)
            .FirstOrDefaultAsync(u => u.Id == currentUser.UserId);

        if (user is null)
        {
            return NotFound();
        }

        user.FirstName = string.IsNullOrWhiteSpace(request.FirstName) ? null : request.FirstName.Trim();
        user.LastName = string.IsNullOrWhiteSpace(request.LastName) ? null : request.LastName.Trim();

        db.UserPhoneNumbers.RemoveRange(user.PhoneNumbers);
        db.UserContactEmails.RemoveRange(user.ContactEmails);

        var phoneNumbers = request.PhoneNumbers
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Select(n => new UserPhoneNumber { UserId = user.Id, Number = n.Trim() })
            .ToList();
        var contactEmails = request.ContactEmails
            .Where(e => !string.IsNullOrWhiteSpace(e))
            .Select(e => new UserContactEmail { UserId = user.Id, Email = e.Trim() })
            .ToList();

        db.UserPhoneNumbers.AddRange(phoneNumbers);
        db.UserContactEmails.AddRange(contactEmails);

        await db.SaveChangesAsync();

        return Ok(new UserProfileResponse(
            user.Id,
            user.Email,
            user.FirstName,
            user.LastName,
            phoneNumbers.Select(p => p.Number).ToList(),
            contactEmails.Select(e => e.Email).ToList()
        ));
    }

    // B-09: yanlış mevcut parola 401 değil 400 döner; arayüz 401'i "oturum bitti" sayıp çıkış yaptırabilir.
    [HttpPut("me/password")]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> ChangeMyPassword(ChangePasswordRequest request)
    {
        var renewed = await authService.ChangePasswordAsync(currentUser.UserId, request.CurrentPassword, request.NewPassword);
        if (renewed is null)
        {
            return BadRequest(ApiErrorBody.Create("account.currentPasswordWrong", "Current password is incorrect."));
        }

        activityLog.Log(currentUser.UserId, "Hesap parolasını değiştirdi.", ActivityCategory.Edit);
        await db.SaveChangesAsync();
        return Ok(renewed);
    }

    private static UserProfileResponse ToProfileResponse(User user) => new(
        user.Id,
        user.Email,
        user.FirstName,
        user.LastName,
        user.PhoneNumbers.Select(p => p.Number).ToList(),
        user.ContactEmails.Select(e => e.Email).ToList()
    );
}
