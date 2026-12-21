using Backend.Modules.Auth;

namespace Backend.Modules.Users;

public record UserPermissionResponse(
    int Id,
    string Email,
    string? FirstName,
    string? LastName,
    Role Role,
    Role? PreviousRole,
    DateTime? TemporaryRoleExpiresAt,
    DateTime? AnonymizedAt
);

public record SetUserPermissionRequest(Role Role);

public record ChangePasswordRequest(string CurrentPassword, string NewPassword);

// Admin'in hesap açma isteği; rol verilmezse Çalışma Yetkisi (Admin burada verilemez).
public record CreateUserApiRequest(string Email, string Password, string FirstName, string LastName, string Phone, Role? Role);

public record SetTemporaryPermissionRequest(Role Role, DateTime ExpiresAt);

public record UserProfileResponse(
    int Id,
    string Email,
    string? FirstName,
    string? LastName,
    List<string> PhoneNumbers,
    List<string> ContactEmails
);

public record UpdateProfileRequest(
    string? FirstName,
    string? LastName,
    List<string> PhoneNumbers,
    List<string> ContactEmails
);

// KVKK madde 11 (ilgili kişi hakları) erişim/taşınabilirlik talebi karşılığı —
// admin'in bir kullanıcı hakkında sistemde tutulan tüm kişisel veriyi dışa aktarmasını sağlar.
public record UserDataExportResponse(
    int Id,
    string Email,
    string? FirstName,
    string? LastName,
    Role Role,
    DateTime CreatedAt,
    List<string> PhoneNumbers,
    List<string> ContactEmails,
    List<UserExportActivityEntry> ActivityLog
);

public record UserExportActivityEntry(string Message, string Category, DateTime CreatedAt);
