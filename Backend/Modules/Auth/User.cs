namespace Backend.Modules.Auth;

public class User
{
    public int Id { get; set; }
    public required string Email { get; set; }
    public required string PasswordHash { get; set; }
    public Role Role { get; set; } = Role.CalismaYetkisi;
    // Set together: while both are non-null, Role holds a temporary override and
    // PreviousRole is what TemporaryPermissionService restores once ExpiresAt passes.
    public Role? PreviousRole { get; set; }
    public DateTime? TemporaryRoleExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    // Non-null once an admin has erased this user's personal data for a KVKK request.
    // The row itself is kept (most FKs to User are Restrict, so it can't be hard-deleted
    // without breaking every table that references it as an author/assignee/etc.) — only
    // the personally-identifying fields are scrubbed and login is blocked.
    public DateTime? AnonymizedAt { get; set; }
    // B-04: token'a yazılır ve her istekte karşılaştırılır; parola değişince artırılır, böylece
    // o ana kadar verilmiş bütün token'lar geçersiz olur (7 günlük JWT'yi iptal etmenin yolu).
    public int TokenVersion { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public ICollection<UserPhoneNumber> PhoneNumbers { get; set; } = new List<UserPhoneNumber>();
    public ICollection<UserContactEmail> ContactEmails { get; set; } = new List<UserContactEmail>();
}
