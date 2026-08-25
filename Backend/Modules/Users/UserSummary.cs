using Backend.Modules.Auth;

namespace Backend.Modules.Users;

// Role, "Yetkilendir" seçicisinin varsayılan öneri seviyesini (kişinin genel rolüne göre)
// belirleyebilmesi için burada — Ziyaretçi/Admin hassas bir bilgi değil, ekip içi bir araçta
// herkesin görmesinde sakınca yok.
public record UserSummary(int Id, string Email, string? FirstName, string? LastName, Role Role);
